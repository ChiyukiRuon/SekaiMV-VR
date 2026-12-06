#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <unknwn.h>
#include <GL/gl.h>
#define XR_USE_PLATFORM_WIN32
#define XR_USE_GRAPHICS_API_OPENGL
#define XR_NO_PROTOTYPES
#include <openxr/openxr_platform.h>
#include <algorithm>
#include <array>
#include <cstring>
#include <mutex>
#include <stdexcept>
#include <string>
#include <vector>

namespace {
#define XR_FUNCTIONS(F) F(CreateInstance) F(DestroyInstance) F(GetSystem) F(CreateSession) F(DestroySession) F(EnumerateViewConfigurationViews) F(EnumerateSwapchainFormats) F(CreateSwapchain) F(EnumerateSwapchainImages) F(CreateReferenceSpace) F(PollEvent) F(BeginSession) F(EndSession) F(WaitFrame) F(BeginFrame) F(LocateViews) F(AcquireSwapchainImage) F(WaitSwapchainImage) F(ReleaseSwapchainImage) F(EndFrame) F(StringToPath) F(CreateActionSet) F(CreateAction) F(SuggestInteractionProfileBindings) F(AttachSessionActionSets) F(SyncActions) F(GetActionStateBoolean)
#define DECLARE(name) PFN_xr##name xr##name;
XR_FUNCTIONS(DECLARE)
PFN_xrGetInstanceProcAddr getProc;
using CopyImage = void(APIENTRY *)(GLuint, GLenum, GLint, GLint, GLint, GLint, GLuint, GLenum, GLint, GLint, GLint, GLint, GLsizei, GLsizei, GLsizei);
CopyImage copyImage;
using ReadRegion = void(APIENTRY *)(GLuint, GLint, GLint, GLint, GLint, GLsizei, GLsizei, GLsizei, GLenum, GLenum, GLsizei, void*);
ReadRegion readRegion;
bool verifyCopy;
int verified;
HMODULE loader;
XrInstance instance;
XrSession session;
XrSpace space;
XrActionSet actionSet;
std::array<XrAction, 4> actions;
XrSessionState sessionState;
bool running;
struct Eye { XrSwapchain chain; std::vector<XrSwapchainImageOpenGLKHR> images; int width, height; GLuint source; };
std::array<Eye, 2> eyes;
std::array<XrView, 2> views;
XrFrameState frame;
// All XR and GL calls run on Unity's render thread. The main thread only copies frame data.
std::mutex guard;
enum class Phase { Idle, Waiting, Located, Submitted, Failed };
Phase phase;
std::string error;
int pressed;
unsigned submitted;
bool useViews;
struct ViewData { XrPosef pose; XrFovf fov; int width, height; };

void check(XrResult result, const char* operation) {
    if (XR_FAILED(result)) throw std::runtime_error(std::string(operation) + " (" + std::to_string(result) + ")");
}
#define CALL(name, ...) check(xr##name(__VA_ARGS__), "xr" #name)
XrPath path(const char* name) {
    XrPath value;
    CALL(StringToPath, instance, name, &value);
    return value;
}
void setupInput() {
    XrActionSetCreateInfo set{XR_TYPE_ACTION_SET_CREATE_INFO};
    strcpy_s(set.actionSetName, "audience");
    strcpy_s(set.localizedActionSetName, "Audience");
    CALL(CreateActionSet, instance, &set, &actionSet);
    const char* names[] = {"pause", "recenter", "previous", "next"};
    for (int i = 0; i < 4; ++i) {
        XrActionCreateInfo info{XR_TYPE_ACTION_CREATE_INFO};
        info.actionType = XR_ACTION_TYPE_BOOLEAN_INPUT;
        strcpy_s(info.actionName, names[i]);
        strcpy_s(info.localizedActionName, names[i]);
        CALL(CreateAction, actionSet, &info, &actions[i]);
    }
    for (auto profile : {"oculus/touch_controller", "valve/index_controller", "khr/simple_controller"}) {
        bool simple = strcmp(profile, "khr/simple_controller") == 0;
        bool touch = strcmp(profile, "oculus/touch_controller") == 0;
        const char* buttons[] = {simple ? "select" : "a", simple ? "menu" : "b", simple ? "select" : (touch ? "x" : "a"), simple ? "menu" : (touch ? "y" : "b")};
        std::array<XrActionSuggestedBinding, 4> bindings{};
        for (int i = 0; i < 4; ++i) {
            std::string input = std::string("/user/hand/") + (i < 2 ? "right" : "left") + "/input/" + buttons[i] + "/click";
            bindings[i] = {actions[i], path(input.c_str())};
        }
        XrInteractionProfileSuggestedBinding info{XR_TYPE_INTERACTION_PROFILE_SUGGESTED_BINDING};
        info.interactionProfile = path((std::string("/interaction_profiles/") + profile).c_str());
        info.countSuggestedBindings = 4;
        info.suggestedBindings = bindings.data();
        XrResult result = xrSuggestInteractionProfileBindings(instance, &info);
        if (result != XR_ERROR_PATH_UNSUPPORTED) check(result, "suggest bindings");
    }
    XrSessionActionSetsAttachInfo attach{XR_TYPE_SESSION_ACTION_SETS_ATTACH_INFO};
    attach.countActionSets = 1;
    attach.actionSets = &actionSet;
    CALL(AttachSessionActionSets, session, &attach);
}
void close() {
    if (session) xrDestroySession(session);
    if (instance) xrDestroyInstance(instance);
    session = nullptr;
    instance = nullptr;
    running = false;
    submitted = 0;
    pressed = 0;
    verified = 0;
    eyes = {};
    phase = Phase::Idle;
}
void initialize() {
    close();
    error.clear();
    HGLRC gl = wglGetCurrentContext();
    if (!gl) throw std::runtime_error("No current Unity WGL context on render thread");
    copyImage = reinterpret_cast<CopyImage>(wglGetProcAddress("glCopyImageSubData"));
    readRegion = reinterpret_cast<ReadRegion>(wglGetProcAddress("glGetTextureSubImage"));
    if (!copyImage) throw std::runtime_error("OpenGL 4.3 texture copy unavailable");
    if (!loader) {
        // Load the OpenXR loader shipped beside this plugin.
        HMODULE self;
        GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT, reinterpret_cast<LPCWSTR>(&initialize), &self);
        wchar_t file[MAX_PATH];
        GetModuleFileNameW(self, file, MAX_PATH);
        std::wstring directory(file);
        loader = LoadLibraryW((directory.substr(0, directory.find_last_of(L"\\/") + 1) + L"openxr_loader.dll").c_str());
    }
    if (!loader) throw std::runtime_error("openxr_loader.dll unavailable");
#define LOAD(name) xr##name = reinterpret_cast<PFN_xr##name>(GetProcAddress(loader, "xr" #name)); if (!xr##name) throw std::runtime_error("Missing xr" #name);
    XR_FUNCTIONS(LOAD)
    getProc = reinterpret_cast<PFN_xrGetInstanceProcAddr>(GetProcAddress(loader, "xrGetInstanceProcAddr"));
    XrInstanceCreateInfo create{XR_TYPE_INSTANCE_CREATE_INFO};
    strcpy_s(create.applicationInfo.applicationName, "SekaiMV OpenGL");
    create.applicationInfo.apiVersion = XR_MAKE_VERSION(1, 0, 0);
    const char* ext = XR_KHR_OPENGL_ENABLE_EXTENSION_NAME;
    create.enabledExtensionCount = 1;
    create.enabledExtensionNames = &ext;
    CALL(CreateInstance, &create, &instance);
    XrSystemGetInfo selection{XR_TYPE_SYSTEM_GET_INFO};
    selection.formFactor = XR_FORM_FACTOR_HEAD_MOUNTED_DISPLAY;
    XrSystemId system;
    CALL(GetSystem, instance, &selection, &system);
    PFN_xrGetOpenGLGraphicsRequirementsKHR requirements;
    check(getProc(instance, "xrGetOpenGLGraphicsRequirementsKHR", reinterpret_cast<PFN_xrVoidFunction*>(&requirements)), "GL requirements");
    XrGraphicsRequirementsOpenGLKHR req{XR_TYPE_GRAPHICS_REQUIREMENTS_OPENGL_KHR};
    check(requirements(instance, system, &req), "GL requirements");
    XrGraphicsBindingOpenGLWin32KHR binding{XR_TYPE_GRAPHICS_BINDING_OPENGL_WIN32_KHR};
    binding.hDC = wglGetCurrentDC();
    binding.hGLRC = gl;
    XrSessionCreateInfo info{XR_TYPE_SESSION_CREATE_INFO, &binding};
    info.systemId = system;
    CALL(CreateSession, instance, &info, &session);
    setupInput();
    XrReferenceSpaceCreateInfo reference{XR_TYPE_REFERENCE_SPACE_CREATE_INFO};
    reference.referenceSpaceType = XR_REFERENCE_SPACE_TYPE_LOCAL;
    reference.poseInReferenceSpace.orientation.w = 1;
    CALL(CreateReferenceSpace, session, &reference, &space);
    uint32_t count;
    CALL(EnumerateSwapchainFormats, session, 0, &count, nullptr);
    std::vector<int64_t> formats(count);
    CALL(EnumerateSwapchainFormats, session, count, &count, formats.data());
    const int64_t srgb = 0x8C43, rgba = 0x8058;
    auto has = [&](int64_t f) { return std::find(formats.begin(), formats.end(), f) != formats.end(); };
    if (!has(srgb) && !has(rgba)) throw std::runtime_error("No compatible OpenGL RGBA swapchain format");
    std::array<XrViewConfigurationView, 2> configs{};
    for (auto& config : configs) config.type = XR_TYPE_VIEW_CONFIGURATION_VIEW;
    CALL(EnumerateViewConfigurationViews, instance, system, XR_VIEW_CONFIGURATION_TYPE_PRIMARY_STEREO, 2, &count, configs.data());
    if (count != 2) throw std::runtime_error("Stereo view count differs from two");
    for (int i = 0; i < 2; ++i) {
        auto& eye = eyes[i];
        XrSwapchainCreateInfo chain{XR_TYPE_SWAPCHAIN_CREATE_INFO};
        chain.usageFlags = XR_SWAPCHAIN_USAGE_COLOR_ATTACHMENT_BIT | XR_SWAPCHAIN_USAGE_TRANSFER_DST_BIT;
        chain.format = has(srgb) ? srgb : rgba;
        chain.sampleCount = chain.arraySize = chain.faceCount = chain.mipCount = 1;
        eye.width = chain.width = configs[i].recommendedImageRectWidth;
        eye.height = chain.height = configs[i].recommendedImageRectHeight;
        CALL(CreateSwapchain, session, &chain, &eye.chain);
        CALL(EnumerateSwapchainImages, eye.chain, 0, &count, nullptr);
        eye.images.assign(count, {XR_TYPE_SWAPCHAIN_IMAGE_OPENGL_KHR});
        CALL(EnumerateSwapchainImages, eye.chain, count, &count, reinterpret_cast<XrSwapchainImageBaseHeader*>(eye.images.data()));
    }
    phase = Phase::Waiting;
}
void begin() {
    if (phase != Phase::Waiting) return;
    XrEventDataBuffer event{XR_TYPE_EVENT_DATA_BUFFER};
    XrResult result;
    while ((result = xrPollEvent(instance, &event)) == XR_SUCCESS) {
        if (event.type == XR_TYPE_EVENT_DATA_INSTANCE_LOSS_PENDING) throw std::runtime_error("OpenXR instance lost");
        if (event.type == XR_TYPE_EVENT_DATA_SESSION_STATE_CHANGED) {
            sessionState = reinterpret_cast<XrEventDataSessionStateChanged*>(&event)->state;
            if (sessionState == XR_SESSION_STATE_READY) {
                XrSessionBeginInfo info{XR_TYPE_SESSION_BEGIN_INFO};
                info.primaryViewConfigurationType = XR_VIEW_CONFIGURATION_TYPE_PRIMARY_STEREO;
                CALL(BeginSession, session, &info);
                running = true;
            } else if (sessionState == XR_SESSION_STATE_STOPPING) {
                CALL(EndSession, session);
                running = false;
            } else if (sessionState == XR_SESSION_STATE_LOSS_PENDING || sessionState == XR_SESSION_STATE_EXITING) throw std::runtime_error("SteamVR session ended");
        }
        event = {XR_TYPE_EVENT_DATA_BUFFER};
    }
    check(result, "xrPollEvent");
    if (!running) return;
    XrFrameWaitInfo wait{XR_TYPE_FRAME_WAIT_INFO};
    frame = {XR_TYPE_FRAME_STATE};
    CALL(WaitFrame, session, &wait, &frame);
    XrFrameBeginInfo start{XR_TYPE_FRAME_BEGIN_INFO};
    CALL(BeginFrame, session, &start);
    XrViewLocateInfo locate{XR_TYPE_VIEW_LOCATE_INFO};
    locate.viewConfigurationType = XR_VIEW_CONFIGURATION_TYPE_PRIMARY_STEREO;
    locate.displayTime = frame.predictedDisplayTime;
    locate.space = space;
    XrViewState state{XR_TYPE_VIEW_STATE};
    for (auto& v : views) v = {XR_TYPE_VIEW};
    uint32_t count;
    CALL(LocateViews, session, &locate, &state, 2, &count, views.data());
    constexpr auto valid = XR_VIEW_STATE_POSITION_VALID_BIT | XR_VIEW_STATE_ORIENTATION_VALID_BIT;
    useViews = frame.shouldRender && count == 2 && (state.viewStateFlags & valid) == valid;
    pressed = 0;
    if (sessionState == XR_SESSION_STATE_FOCUSED) {
        XrActiveActionSet active{actionSet, XR_NULL_PATH};
        XrActionsSyncInfo sync{XR_TYPE_ACTIONS_SYNC_INFO};
        sync.countActiveActionSets = 1;
        sync.activeActionSets = &active;
        CALL(SyncActions, session, &sync);
        for (int i = 0; i < 4; ++i) {
            XrActionStateGetInfo get{XR_TYPE_ACTION_STATE_GET_INFO};
            get.action = actions[i];
            XrActionStateBoolean value{XR_TYPE_ACTION_STATE_BOOLEAN};
            CALL(GetActionStateBoolean, session, &get, &value);
            if (value.isActive && value.currentState && value.changedSinceLastSync) pressed |= 1 << i;
        }
    }
    phase = Phase::Located;
}
void end() {
    if (phase != Phase::Submitted) return;
    std::array<XrCompositionLayerProjectionView, 2> projections{};
    if (useViews) for (int i = 0; i < 2; ++i) {
        auto& eye = eyes[i];
        uint32_t index;
        XrSwapchainImageAcquireInfo acquire{XR_TYPE_SWAPCHAIN_IMAGE_ACQUIRE_INFO};
        CALL(AcquireSwapchainImage, eye.chain, &acquire, &index);
        XrSwapchainImageWaitInfo wait{XR_TYPE_SWAPCHAIN_IMAGE_WAIT_INFO};
        wait.timeout = XR_INFINITE_DURATION;
        CALL(WaitSwapchainImage, eye.chain, &wait);
        const auto destination = eye.images[index].image;
        while (glGetError() != GL_NO_ERROR) {}
        copyImage(eye.source, GL_TEXTURE_2D, 0, 0, 0, 0, destination, GL_TEXTURE_2D, 0, 0, 0, 0, eye.width, eye.height, 1);
        if (auto copyError = glGetError()) throw std::runtime_error("OpenGL eye copy failed: GL error " + std::to_string(copyError));
        if (verifyCopy && readRegion) {
            std::array<unsigned char, 16 * 16 * 4> source{}, received{};
            // Sample the image before releasing ownership to the compositor.
            for (int y = 1; y <= 3; ++y) for (int x = 1; x <= 3; ++x) {
                int sx = eye.width * x / 4, sy = eye.height * y / 4;
                readRegion(eye.source, 0, sx, sy, 0, 16, 16, 1, GL_RGBA, GL_UNSIGNED_BYTE, sizeof(source), source.data());
                readRegion(destination, 0, sx, sy, 0, 16, 16, 1, GL_RGBA, GL_UNSIGNED_BYTE, sizeof(received), received.data());
                if (glGetError() || source != received) throw std::runtime_error("OpenGL eye swapchain pixel comparison failed");
            }
            verified |= 1 << i;
        }
        glFlush();
        XrSwapchainImageReleaseInfo release{XR_TYPE_SWAPCHAIN_IMAGE_RELEASE_INFO};
        CALL(ReleaseSwapchainImage, eye.chain, &release);
        auto& p = projections[i];
        p.type = XR_TYPE_COMPOSITION_LAYER_PROJECTION_VIEW;
        p.pose = views[i].pose;
        p.fov = views[i].fov;
        p.subImage.swapchain = eye.chain;
        p.subImage.imageRect.extent = {eye.width, eye.height};
    }
    XrCompositionLayerProjection layer{XR_TYPE_COMPOSITION_LAYER_PROJECTION};
    layer.space = space;
    layer.viewCount = 2;
    layer.views = projections.data();
    auto header = reinterpret_cast<const XrCompositionLayerBaseHeader*>(&layer);
    XrFrameEndInfo finish{XR_TYPE_FRAME_END_INFO};
    finish.displayTime = frame.predictedDisplayTime;
    finish.environmentBlendMode = XR_ENVIRONMENT_BLEND_MODE_OPAQUE;
    finish.layerCount = useViews ? 1 : 0;
    finish.layers = useViews ? &header : nullptr;
    CALL(EndFrame, session, &finish);
    if (useViews) ++submitted;
    phase = Phase::Waiting;
}
void APIENTRY renderEvent(int event) {
    std::lock_guard<std::mutex> lock(guard);
    try {
        if (event == 0) initialize();
        if (event == 1) begin();
        if (event == 2) end();
        if (event == 3) close();
    } catch (const std::exception& ex) {
        error = ex.what();
        close();
        phase = Phase::Failed;
    }
}
}
#define EXPORT extern "C" __declspec(dllexport)
EXPORT void* GetRenderEvent() { return reinterpret_cast<void*>(&renderEvent); }
EXPORT int ReadFrame(ViewData* data, int* buttons, unsigned* count, int* verifiedEyes, char* message, int capacity) {
    std::lock_guard<std::mutex> lock(guard);
    *count = submitted;
    *verifiedEyes = verified;
    if (phase == Phase::Failed) { strncpy_s(message, capacity, error.c_str(), _TRUNCATE); return -1; }
    if (phase != Phase::Located) return 0;
    for (int i = 0; i < 2; ++i) data[i] = {views[i].pose, views[i].fov, eyes[i].width, eyes[i].height};
    *buttons = pressed;
    return useViews ? 2 : 1;
}
EXPORT void SetTextures(unsigned left, unsigned right, int verify) {
    std::lock_guard<std::mutex> lock(guard);
    if (phase != Phase::Located) return;
    eyes[0].source = left;
    eyes[1].source = right;
    useViews = useViews && left && right;
    verifyCopy = verify != 0;
    if (verifyCopy) verified = 0;
    phase = Phase::Submitted;
}
