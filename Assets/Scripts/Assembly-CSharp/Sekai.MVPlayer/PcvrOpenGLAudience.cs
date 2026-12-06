using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Sekai.MVPlayer
{
    // The song camera owns the Sekai renderer, including its animated mask, monitor and post passes.
    // Render it once per predicted eye after its normal desktop/monitor frame has completed.
    public sealed class PcvrOpenGLAudience : MonoBehaviour
    {
        [Serializable]
        internal class Seat
        {
            public int musicId;
            public Vector3 center = new Vector3(0, 1.35f, 5);
            public float yaw = 180;
            public float separation = 2;
            public float sideYaw = 20;
        }

        [Serializable]
        private class Seats
        {
            public Seat[] songs;
        }

        internal static bool HasArgument(string arg) => Array.IndexOf(Environment.GetCommandLineArgs(), arg) >= 0;
        internal static bool Requested => Application.platform == RuntimePlatform.WindowsPlayer && HasArgument("-pcvr");

        internal static Seat LoadSeat(int musicId)
        {
            var config = Resources.Load<TextAsset>("pcvr/seats");
            var seats = config != null ? JsonUtility.FromJson<Seats>(config.text)?.songs : null;
            return seats == null ? new Seat() : Array.Find(seats, item => item.musicId == musicId) ?? new Seat();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct View
        {
            public Quaternion orientation;
            public Vector3 position;
            public float left, right, up, down;
            public int width, height;
            public Vector3 Position => new Vector3(position.x, position.y, -position.z);
            public Quaternion Rotation => new Quaternion(-orientation.x, -orientation.y, orientation.z, orientation.w);
        }

        private const string Plugin = "SekaiOpenGLXR";
        [DllImport(Plugin)] private static extern IntPtr GetRenderEvent();
        [DllImport(Plugin)] private static extern int ReadFrame([Out] View[] views, out int buttons, out uint submitted, out int verifiedEyes, StringBuilder message, int capacity);
        [DllImport(Plugin)] private static extern void SetTextures(uint left, uint right, int verify);
        private readonly View[] views = new View[2];
        private readonly RenderTexture[] textures = new RenderTexture[2];
        private readonly uint[] ids = new uint[2];
        private readonly StringBuilder message = new StringBuilder(512);
        private MVPlayerController player;
        private Transform stage;
        private IntPtr callback;
        private bool active, seated, capture, logged;
        private int seat;
        private Seat placement;
        private bool awaitingVerification;
        private string status;
        private Vector3 neutral;
        private Quaternion neutralYaw;

        internal void Setup(MVPlayerController owner)
        {
            player = owner;
            placement = LoadSeat(owner.MusicId);
            stage = Sekai.Live.Model.MusicVideoModel.Instance?.MainStageModel?.StageObj?.transform;
            StartSession();
        }

        private void StartSession()
        {
            if (active || player.IsRecorderBusy) return;
            try
            {
                callback = GetRenderEvent();
                status = "正在连接 SteamVR";
                GL.IssuePluginEvent(callback, 0);
                active = true;
                StartCoroutine(RenderFrames());
            }
            catch (Exception e) { ReportFailure(e); }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8))
            {
                if (active) Leave();
                else StartSession();
            }
            if (Input.GetKeyDown(KeyCode.F7) && HasArgument("-pcvr-capture-eyes")) capture = true;
        }

        private IEnumerator RenderFrames()
        {
            var endOfFrame = new WaitForEndOfFrame();
            while (active)
            {
                yield return endOfFrame;
                try
                {
                    int state = ReadFrame(views, out int buttons, out uint count, out int verified, message, message.Capacity);
                    if (state < 0) throw new InvalidOperationException(message.ToString());
                    if (count > 0 && !logged)
                    {
                        status = null;
                        Debug.Log($"[PCVR-GL] SteamVR accepted stereo projection, {views[0].width}x{views[0].height} per eye, OpenGL {SystemInfo.graphicsDeviceVersion}");
                        logged = true;
                    }
                    if (awaitingVerification && verified == 3)
                    {
                        Debug.Log("[PCVR-GL] Verified both acquired OpenXR swapchain images against the eye textures");
                        awaitingVerification = false;
                    }
                    if (state > 0)
                    {
                        bool verify = state == 2 && capture;
                        if (state == 2) RenderStereo(buttons);
                        SetTextures(state == 2 ? ids[0] : 0, state == 2 ? ids[1] : 0, verify ? 1 : 0);
                        if (verify) awaitingVerification = true;
                        GL.IssuePluginEvent(callback, 2);
                    }
                    GL.IssuePluginEvent(callback, 1);
                }
                catch (Exception e)
                {
                    Leave();
                    ReportFailure(e);
                }
            }
        }

        private void RenderStereo(int buttons)
        {
            if (!seated || (buttons & 2) != 0 || Input.GetKeyDown(KeyCode.F9))
            {
                neutral = (views[0].Position + views[1].Position) * 0.5f;
                neutralYaw = Quaternion.Euler(0, Quaternion.Slerp(views[0].Rotation, views[1].Rotation, 0.5f).eulerAngles.y, 0);
            }
            if (!seated)
            {
                player.SetAudienceOutput(true);
                seated = true;
            }
            if ((buttons & 1) != 0) player.TogglePause();
            if ((buttons & 4) != 0 || Input.GetKeyDown(KeyCode.F10)) seat = (seat + 2) % 3;
            if ((buttons & 8) != 0 || Input.GetKeyDown(KeyCode.F11)) seat = (seat + 1) % 3;
            int side = seat == 1 ? 1 : seat == 2 ? -1 : 0;
            Vector3 origin = placement.center + Quaternion.Euler(0, placement.yaw, 0) * Vector3.right * (side * placement.separation);
            Quaternion facing = Quaternion.Euler(0, placement.yaw - side * placement.sideYaw, 0);
            if (stage != null)
            {
                origin = stage.TransformPoint(origin);
                facing = stage.rotation * facing;
            }
            Quaternion rotation = facing * Quaternion.Inverse(neutralYaw);
            Camera camera = player.MainCamera;
            RenderTexture target = camera.targetTexture;
            Rect rect = camera.rect;
            Matrix4x4 projection = camera.projectionMatrix;
            Transform cameraTransform = camera.transform;
            Vector3 position = cameraTransform.localPosition;
            Quaternion orientation = cameraTransform.localRotation;
            try
            {
                for (int i = 0; i < 2; ++i)
                {
                    View v = views[i];
                    if (textures[i] == null)
                    {
                        var texture = new RenderTexture(v.width, v.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                        texture.name = "Sekai OpenXR eye " + i;
                        if (!texture.Create()) throw new InvalidOperationException("Could not create eye texture");
                        textures[i] = texture;
                        ids[i] = (uint)texture.GetNativeTexturePtr().ToInt64();
                    }
                    camera.targetTexture = textures[i];
                    camera.rect = new Rect(0, 0, 1, 1);
                    cameraTransform.SetPositionAndRotation(origin + rotation * (v.Position - neutral), rotation * v.Rotation);
                    float n = camera.nearClipPlane;
                    camera.projectionMatrix = Matrix4x4.Frustum(Mathf.Tan(v.left) * n, Mathf.Tan(v.right) * n,
                        Mathf.Tan(v.down) * n, Mathf.Tan(v.up) * n, n, camera.farClipPlane);
                    camera.Render();
                }
                if (capture)
                {
                    capture = false;
                    SaveEyes();
                }
            }
            finally
            {
                cameraTransform.SetLocalPositionAndRotation(position, orientation);
                camera.targetTexture = target;
                camera.rect = rect;
                camera.ResetProjectionMatrix();
                if (camera.projectionMatrix != projection) camera.projectionMatrix = projection;
            }
        }

        private void SaveEyes()
        {
            string folder = Path.Combine(Application.persistentDataPath, "pcvr-tests",
                $"GL-{player.MusicId}-{player.TimeMs}-{DateTime.Now:yyyyMMdd-HHmmssfff}");
            Directory.CreateDirectory(folder);
            var previous = RenderTexture.active;
            try
            {
                for (int i = 0; i < 2; ++i)
                {
                    var rt = textures[i];
                    RenderTexture.active = rt;
                    var cpu = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    try
                    {
                        cpu.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                        File.WriteAllBytes(Path.Combine(folder, $"eye-{i}.png"), cpu.EncodeToPNG());
                    }
                    finally { Destroy(cpu); }
                }
            }
            finally { RenderTexture.active = previous; }
            Debug.Log("[PCVR-GL] Saved eyes " + folder);
        }

        internal void Leave()
        {
            if (!active) return;
            active = false;
            StopAllCoroutines();
            GL.IssuePluginEvent(callback, 3);
            if (seated && player != null) player.SetAudienceOutput(false);
            for (int i = 0; i < 2; ++i)
            {
                if (textures[i] != null) Destroy(textures[i]);
                textures[i] = null;
            }
            seated = logged = false;
            awaitingVerification = false;
            status = null;
        }

        private void ReportFailure(Exception e)
        {
            status = e.Message + "。F8 重试";
            Debug.LogError("[PCVR-GL] " + e);
        }

        private void OnGUI()
        {
            if (!string.IsNullOrEmpty(status)) GUI.Box(new Rect(10, Screen.height - 46, Mathf.Min(Screen.width - 20, 560), 34), status);
        }

        private void OnDestroy() => Leave();
    }
}
