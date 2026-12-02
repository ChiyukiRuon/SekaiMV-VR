using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using ReSekai;

namespace Sekai.MVPlayer
{
	/// <summary>
	/// Start panel (Title.unity): sync master data and the manifest, pick an MV, its vocal and the members per slot,
	/// open the game's costume screen for a slot, then play the MV the way the game's MV-only deck does.
	/// Layout and the sync/preload steps follow SekaiCP's CPBootDashboard.
	/// </summary>
	public class MVBootDashboard : MonoBehaviour
	{
		private const string PrefMusic = "LAST_MUSIC";
		private const string PrefVocal = "LAST_VOCAL";
		private const string PrefOriginal = "ORIGINAL_MEMBER";
		private const string PrefSlotsMusic = "SLOTS_FOR";

		/// <summary>Bundles the OutGame screens load synchronously; fetched before entering (SekaiCP's list without the profile ones).</summary>
		private static readonly string[] PreloadPrefixes = { "font/", "ui/", "character/character_select" };

		private static readonly Dictionary<UnitType, string> UnitNames = new Dictionary<UnitType, string>
		{
			{ UnitType.piapro, "VIRTUAL SINGER" },
			{ UnitType.light_sound, "Leo/need" },
			{ UnitType.idol, "MORE MORE JUMP!" },
			{ UnitType.street, "Vivid BAD SQUAD" },
			{ UnitType.theme_park, "ワンダーランズ×ショウタイム" },
			{ UnitType.school_refusal, "25時、ナイトコードで。" }
		};

		private static bool started;

		private string status = string.Empty;
		private float progress;
		private bool busy;
		private bool ready;
		private bool confirmQuit;
		private bool confirmClear;
		private bool showSettings;
		private Vector2 settingsScroll;
		private string search = string.Empty;
		private Vector2 listScroll;
		private Vector2 detailScroll;
		private Vector2 pickerScroll;
		private CancellationTokenSource cts;

		private List<MasterMusicAll> musics = new List<MasterMusicAll>();
		private int musicId;
		private int vocalId;
		private bool originalMember = true;

		/// <summary>Slot whose character is being picked (-1 = none); a virtual singer then picks a unit.</summary>
		private int pickSlot = -1;
		private MasterGameCharacter pickCharacter;

		private static MasterDataManager Master => CP.SingletonMonoBehaviour<MasterDataManager>.Instance;

		/// <summary>
		/// The game's SceneEntryPoint.Awake loads the built-in wordings before it creates the singletons
		/// (ApplicationLogger reads its format strings when it starts). Title.unity has no SceneEntryPoint.
		/// </summary>
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		private static void LoadBuiltInWordings()
		{
			WordingManager.Init();
		}

		private void Start()
		{
			Screen.sleepTimeout = SleepTimeout.NeverSleep;
			musicId = PlayerPrefs.GetInt(PrefMusic, 0);
			vocalId = PlayerPrefs.GetInt(PrefVocal, 0);
			originalMember = PlayerPrefs.GetInt(PrefOriginal, 1) == 1;
			if (started && MVCdn.IsReady)
			{
				// Back from OutGame or the MV: everything is still loaded.
				ready = true;
				BuildMusicList();
				status = ReadyText();
				return;
			}
			started = true;
			StartupAsync().Forget();
		}

		private void OnDestroy()
		{
			cts?.Cancel();
			cts?.Dispose();
			cts = null;
		}

		private void Update()
		{
			if (!Input.GetKeyDown(KeyCode.Escape))
			{
				return;
			}
			if (pickSlot >= 0)
			{
				ClosePicker();
			}
			else if (showSettings)
			{
				showSettings = false;
			}
			else if (confirmClear)
			{
				confirmClear = false;
			}
			else if (confirmQuit)
			{
				confirmQuit = false;
			}
			else if (busy)
			{
				cts?.Cancel();
			}
			else
			{
				confirmQuit = true;
			}
		}

		private string loggedStatus;

		private void LateUpdate()
		{
			// The status line also goes to Player.log, for checking a run from outside.
			if (status != loggedStatus)
			{
				loggedStatus = status;
				Debug.Log("[SekaiMV] " + status);
			}
		}

		// ------------------------------------------------------------------ work

		private void SetStatus(string text)
		{
			status = text;
		}

		private async UniTask RunBusy(Func<CancellationToken, UniTask> job)
		{
			if (busy)
			{
				return;
			}
			busy = true;
			progress = 0f;
			cts?.Dispose();
			cts = new CancellationTokenSource();
			try
			{
				await job(cts.Token);
			}
			catch (OperationCanceledException)
			{
				status = "已取消";
			}
			catch (Exception ex)
			{
				Debug.LogException(ex);
				status = "出错：" + ex.Message;
			}
			finally
			{
				busy = false;
				progress = 0f;
			}
		}

		private async UniTaskVoid StartupAsync()
		{
			await RunBusy(ct => SyncCore(false, ct));
		}

		private async UniTaskVoid SyncAsync()
		{
			await RunBusy(ct => SyncCore(false, ct));
		}

		private async UniTask SyncCore(bool forceCookie, CancellationToken ct)
		{
			ready = false;
			bool online = await MVCdn.SyncAsync(forceCookie, SetStatus, ct);
			if (!online)
			{
				ct.ThrowIfCancellationRequested();
				string why = status;
				if (!await MVCdn.LoadCachedAsync(SetStatus))
				{
					status = why + "（第一次使用需要联网）";
					return;
				}
				status = "离线：只能播放已下载的 MV。" + why;
			}
			// What TitleController did after loading master data: UI texts come from the wordings table.
			WordingManager.Init();
			WordingManager.AddMasterWording();
			MVMock.Use(MVCdn.MasterDir(EnvironmentConfig.VersionData.DataVersion));
			BuildMusicList();
			if (online)
			{
				await PreloadAsync(ct);
				status = ReadyText();
			}
			ready = true;
		}

		private async UniTask PreloadAsync(CancellationToken ct)
		{
			AssetBundleManager bundles = CP.SingletonMonoBehaviour<AssetBundleManager>.Instance;
			List<string> names = bundles.GetServerBundleNamesStartingWith(PreloadPrefixes);
			List<string> missing = MVCdn.GetMissingBundles(names);
			if (missing.Count > 0)
			{
				await MVCdn.DownloadBundlesAsync(missing, (text, p) =>
				{
					status = "下载基础资源 " + text;
					progress = p * 0.8f;
				}, ct);
			}
			await ReSekaiBundlePatcher.PrepareAsync(MVCdn.GetStoragePaths(names), (done, total) =>
			{
				status = $"转换贴图 {done}/{total}（每个文件只做一次）";
				progress = 0.8f + 0.2f * done / Mathf.Max(1, total);
			}, ct);
		}

		private string ReadyText()
		{
			return $"就绪  数据 {EnvironmentConfig.VersionData.DataVersion}  {musics.Count} 首 3D MV";
		}

		/// <summary>Songs that have a 3D MV (MusicCategory.mv), newest first.</summary>
		private void BuildMusicList()
		{
			musics = Master.GetMasterMusicAllMap().Values
				.Where(m => m.music != null && m.music.Categories != null && m.music.Categories.Contains(MusicCategory.mv))
				.OrderByDescending(m => m.music.publishedAt).ThenByDescending(m => m.id).ToList();
			if (musics.Count > 0 && musics.All(m => m.id != musicId))
			{
				SelectMusic(musics[0].id);
			}
			else if (musicId != 0)
			{
				EnsureVocal();
				EnsureSlots();
			}
		}

		/// <summary>Null until the master data is in (the list is built from it), so drawing before the first sync is safe.</summary>
		private MasterMusicAll Current => musicId == 0 || musics.Count == 0 ? null : Master.GetMasterMusicAll(musicId);

		private void SelectMusic(int id)
		{
			musicId = id;
			vocalId = 0;
			EnsureVocal();
			EnsureSlots();
			PlayerPrefs.SetInt(PrefMusic, musicId);
			PlayerPrefs.SetInt(PrefVocal, vocalId);
			PlayerPrefs.Save();
		}

		private void EnsureVocal()
		{
			MasterMusicVocal[] vocals = Current?.musicVocals ?? new MasterMusicVocal[0];
			if (vocals.Length > 0 && vocals.All(v => v.id != vocalId))
			{
				vocalId = DefaultVocalId(Current) ?? vocals.OrderBy(v => v.seq).First().id;
			}
		}

		/// <summary>
		/// The vocal the game starts an MV with for the current music version setting
		/// (MusicVideoConfirmContent.SetupVocalBgm → MusicUtility.GetMasterMusicVocal(musicAll, DefaultMusicType)).
		/// </summary>
		private static int? DefaultVocalId(MasterMusicAll music)
		{
			if (music == null)
			{
				return null;
			}
			MasterMusicVocalModel vocal = MusicUtility.GetMasterMusicVocal(new MasterMusicAllModel(music), MusicType);
			return vocal?.Id;
		}

		/// <summary>The game's own "default music" setting (セカイver. / オリジナルver.): which MV member table the MV uses.</summary>
		private static DefaultMusicType MusicType => ApplicationLocalSettings.LoadFromStorage().DefaultMusicType;

		/// <summary>True when the MV has its own member table for both versions (MusicUtility.TryGetMusicVideoCharacterTable).</summary>
		private static bool HasBothMusicTypes(MasterMusicAll music)
		{
			return music != null && MusicUtility.TryGetMusicVideoCharacterTable(music, out var table)
				&& table.ContainsKey(DefaultMusicType.sekai) && table.ContainsKey(DefaultMusicType.original_music);
		}

		private void SetMusicType(DefaultMusicType type)
		{
			ApplicationLocalSettings settings = ApplicationLocalSettings.LoadFromStorage();
			settings.DefaultMusicVer = (int)type;
			ApplicationLocalSettings.SaveToStorage(settings);
			// Another member table: start from its own members and the version's default vocal, as a fresh MV would.
			vocalId = DefaultVocalId(Current) ?? vocalId;
			PlayerPrefs.SetInt(PrefVocal, vocalId);
			PlayerPrefs.SetString(PrefSlotsMusic, string.Empty);
			EnsureSlots();
		}

		private string SlotsKey => $"{musicId}:{(int)MusicType}";

		/// <summary>A new MV (or member table) starts from its own members; the slots stay as the player left them otherwise.</summary>
		private void EnsureSlots()
		{
			if (PlayerPrefs.GetString(PrefSlotsMusic, string.Empty) != SlotsKey || !MVDeck.IsComplete(musicId))
			{
				MVDeck.SetOriginalMembers(musicId);
				PlayerPrefs.SetString(PrefSlotsMusic, SlotsKey);
				PlayerPrefs.Save();
			}
			MVDeck.FillCostumes();
		}

		/// <summary>Null when the MV starts, otherwise why not.</summary>
		private string Play()
		{
			if (!ready || busy || musicId == 0 || vocalId == 0)
			{
				return busy ? "正在忙：" + status : "列表还没准备好";
			}
			if (!MVDeck.IsComplete(musicId))
			{
				status = "有空位：每个位置都要有角色";
				return status;
			}
			PlayerPrefs.SetInt(PrefOriginal, originalMember ? 1 : 0);
			PlayerPrefs.Save();
			MVLaunch.RequestPlay(musicId, vocalId, originalMember);
			return null;
		}

		// ---- for the remote control (ReSekaiRemote)

		public bool IsBusy => busy;

		public bool IsReady => ready;

		public string StatusLine => status;

		public float Progress => progress;

		/// <summary>The 3D MVs whose title or id contains the query.</summary>
		public List<MasterMusicAll> FindMusics(string query)
		{
			query = (query ?? string.Empty).Trim();
			if (query.Length == 0)
			{
				return musics.ToList();
			}
			return musics.Where(m => m.id.ToString() == query || (m.music.title ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
				|| (m.music.pronunciation ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
		}

		public static string DescribeVocal(MasterMusicVocal v) => VocalName(v);

		/// <summary>The panel's own steps: pick the MV, the version, the vocal and the members, then play. Null when it starts.</summary>
		public string RemotePlay(int id, int? vocal, DefaultMusicType? type, bool? original, IList<(int character, UnitType? unit)> members)
		{
			if (!ready || busy)
			{
				return busy ? "正在忙：" + status : "列表还没准备好（等同步完成）";
			}
			MasterMusicAll music = musics.FirstOrDefault(m => m.id == id);
			if (music == null)
			{
				return $"没有编号为 {id} 的 3D MV（用 list_mvs 查）";
			}
			if (musicId != id)
			{
				SelectMusic(id);
			}
			if (type.HasValue && type.Value != MusicType)
			{
				if (!HasBothMusicTypes(music))
				{
					return "这首 MV 只有一种成员版本";
				}
				SetMusicType(type.Value);
			}
			if (vocal.HasValue)
			{
				if (music.musicVocals == null || music.musicVocals.All(v => v.id != vocal.Value))
				{
					return $"这首歌没有编号为 {vocal.Value} 的演唱版本";
				}
				vocalId = vocal.Value;
				PlayerPrefs.SetInt(PrefVocal, vocalId);
			}
			if (members != null)
			{
				int slots = MVDeck.SlotCount(id);
				if (members.Count != slots)
				{
					return $"这首 MV 有 {slots} 个位置，members 要给 {slots} 个";
				}
				for (int i = 0; i < members.Count; i++)
				{
					MasterGameCharacter character = Master.GetMasterGameCharacter(members[i].character);
					if (character == null)
					{
						return $"没有编号为 {members[i].character} 的角色";
					}
					List<UnitType> units = MVDeck.Units(character);
					UnitType unit = members[i].unit ?? units[0];
					if (!units.Contains(unit))
					{
						return $"{CharacterName(character)} 没有 {unit} 这个团体";
					}
					if (!MVDeck.SetSlot(i, character.id, unit))
					{
						return $"{CharacterName(character)}（{UnitName(unit)}）没有可用的卡";
					}
				}
			}
			if (original.HasValue)
			{
				originalMember = original.Value;
			}
			return Play();
		}

		private static void DrawRemoteSettings()
		{
			GUILayout.Label("远程控制（AI 助手）", ReSekaiGui.Title);
			GUILayout.Label("开启后，拿到下面这句提示词的 AI 助手（任何能发 HTTP 请求的都行）可以控制本程序：选歌和成员、播放、截图、摆机位、编辑关键帧、录制。令牌只能操作本程序，不能执行命令。不用时请关闭。", ReSekaiGui.Small);
			bool running = ReSekaiRemote.IsRunning;
			if (ReSekaiGui.Toggle(running ? "已开启（点此关闭）" : "开启", running))
			{
				if (running) ReSekaiRemote.Stop();
				else ReSekaiRemote.Start(ReSekaiRemote.DefaultPort, null, ReSekaiRemote.LanPreference);
			}
			bool lan = ReSekaiGui.Check("允许局域网访问（手机不连 USB、用 Wi-Fi 时需要）", ReSekaiRemote.LanPreference);
			if (lan != ReSekaiRemote.LanPreference)
			{
				ReSekaiRemote.LanPreference = lan;
				if (ReSekaiRemote.IsRunning) ReSekaiRemote.Start(ReSekaiRemote.Port, null, lan);
			}
			if (!string.IsNullOrEmpty(ReSekaiRemote.LastError)) GUILayout.Label(ReSekaiRemote.LastError, ReSekaiGui.Label);
			if (!ReSekaiRemote.IsRunning) return;
			foreach (string url in ReSekaiRemote.Urls) GUILayout.Label(url + "/help", ReSekaiGui.Label);
			GUILayout.Label("令牌  " + ReSekaiRemote.Token, ReSekaiGui.Label);
			GUILayout.Label("给 AI 的提示词：" + ReSekaiRemote.AgentPrompt(), ReSekaiGui.Small);
			GUILayout.BeginHorizontal();
			if (ReSekaiGui.Btn("复制给 AI 的提示词")) GUIUtility.systemCopyBuffer = ReSekaiRemote.AgentPrompt();
			if (ReSekaiGui.Btn("换令牌")) ReSekaiRemote.NewToken();
			GUILayout.EndHorizontal();
			GUILayout.Label($"把提示词粘贴给 AI，后面接上你要它做的事。手机用 USB 时先 adb forward tcp:{ReSekaiRemote.Port} tcp:{ReSekaiRemote.Port}。", ReSekaiGui.Small);
		}

		private void DrawSettingsPanel(Rect area)
		{
			float w = Mathf.Min(area.width - 20f, 640f);
			float h = Mathf.Min(area.height - 20f, 520f);
			Rect panel = new Rect(area.center.x - w / 2f, area.center.y - h / 2f, w, h);
			ReSekaiGui.Fill(ReSekaiGui.Full, new Color(0f, 0f, 0f, 0.55f));
			GUI.Box(panel, GUIContent.none, ReSekaiGui.Panel);
			Rect inner = new Rect(panel.x + 14f, panel.y + 12f, panel.width - 28f, panel.height - 70f);
			settingsScroll = ReSekaiGui.DragScroll(30, inner, settingsScroll);
			GUILayout.BeginArea(inner);
			settingsScroll = GUILayout.BeginScrollView(settingsScroll);
			GUILayout.Label("下载", ReSekaiGui.Title);
			ReSekaiCacheGui.Draw(() => confirmClear = true);
			DrawRemoteSettings();
			GUILayout.EndScrollView();
			GUILayout.EndArea();
			if (GUI.Button(new Rect(panel.x + 14f, panel.yMax - 52f, panel.width - 28f, 40f), "关闭", ReSekaiGui.ButtonStyle))
			{
				showSettings = false;
			}
		}

		private void OpenCostume(int slot)
		{
			if (!ready || busy)
			{
				return;
			}
			MVLaunch.RequestCostume(slot);
		}

		private void ClosePicker()
		{
			pickSlot = -1;
			pickCharacter = null;
		}

		private void PickCharacter(MasterGameCharacter character)
		{
			List<UnitType> units = MVDeck.Units(character);
			if (units.Count > 1)
			{
				pickCharacter = character;
				return;
			}
			ApplyPick(character, units[0]);
		}

		private void ApplyPick(MasterGameCharacter character, UnitType unit)
		{
			if (!MVDeck.SetSlot(pickSlot, character.id, unit))
			{
				status = $"{CharacterName(character)}（{UnitName(unit)}）没有可用的卡";
			}
			ClosePicker();
		}

		private static string CharacterName(MasterGameCharacter c)
		{
			return c == null ? "?" : (c.firstName ?? string.Empty) + (c.givenName ?? string.Empty);
		}

		private static string UnitName(UnitType unit)
		{
			return UnitNames.TryGetValue(unit, out string name) ? name : unit.ToString();
		}

		private static string VocalName(MasterMusicVocal v)
		{
			string caption = string.IsNullOrEmpty(v.caption) ? v.musicVocalType : v.caption;
			string singers = Singers(v);
			return string.IsNullOrEmpty(singers) ? caption : caption + "  " + singers;
		}

		/// <summary>Who sings this version (game characters and outside characters such as the original singer).</summary>
		private static string Singers(MasterMusicVocal v)
		{
			if (v.characters == null || v.characters.Length == 0)
			{
				return string.Empty;
			}
			return string.Join("・", v.characters.OrderBy(c => c.seq).Select(c =>
			{
				if (c.characterType == "game_character")
				{
					MasterGameCharacter g = Master.GetMasterGameCharacter(c.characterId);
					return g != null ? CharacterName(g) : "?";
				}
				MasterOutsideCharacter o = Master.GetMasterOutsideCharacter(c.characterId);
				return o != null ? o.name : "?";
			}));
		}

		// ------------------------------------------------------------------ drawing

		private void OnGUI()
		{
			ReSekaiGui.Begin();
			ReSekaiGui.Fill(ReSekaiGui.Full, new Color(0.04f, 0.045f, 0.06f, 1f));
			Rect area = ReSekaiGui.Area;
			area = new Rect(area.x + 10f, area.y + 8f, area.width - 20f, area.height - 16f);
			bool modal = confirmQuit || confirmClear || pickSlot >= 0 || showSettings;
			GUI.enabled = !modal;
			DrawHeader(new Rect(area.x, area.y, area.width, 40f));
			DrawStatus(new Rect(area.x, area.y + 46f, area.width, 40f));
			Rect body = new Rect(area.x, area.y + 92f, area.width, area.height - 92f);
			if (area.width < 620f)
			{
				DrawList(new Rect(body.x, body.y, body.width, body.height * 0.45f - 4f));
				DrawDetail(new Rect(body.x, body.y + body.height * 0.45f + 4f, body.width, body.height * 0.55f - 4f));
			}
			else
			{
				float w = body.width * 0.42f;
				DrawList(new Rect(body.x, body.y, w - 4f, body.height));
				DrawDetail(new Rect(body.x + w + 4f, body.y, body.width - w - 4f, body.height));
			}
			GUI.enabled = true;
			if (pickSlot >= 0)
			{
				DrawPicker(area);
			}
			if (showSettings)
			{
				DrawSettingsPanel(area);
			}
			if (confirmClear)
			{
				DrawConfirm(ReSekaiCacheGui.ConfirmText, ClearDownloads, () => confirmClear = false);
			}
			if (confirmQuit)
			{
				DrawConfirm("退出程序？", Application.Quit, () => confirmQuit = false);
			}
			ReSekaiGui.End();
		}

		private void DrawHeader(Rect rect)
		{
			GUILayout.BeginArea(rect);
			GUILayout.BeginHorizontal();
			GUILayout.Label("SekaiMV 3D MV", ReSekaiGui.Title, GUILayout.Height(36f), GUILayout.ExpandWidth(true));
			bool enabled = GUI.enabled;
			if (ReSekaiGui.Btn(ReSekaiRemote.IsRunning ? "设置 ●" : "设置", 84f))
			{
				showSettings = true;
			}
			GUI.enabled = enabled && !busy;
			if (ReSekaiGui.Btn("同步", 76f))
			{
				SyncAsync().Forget();
			}
			GUI.enabled = enabled;
			GUILayout.EndHorizontal();
			GUILayout.EndArea();
		}

		private void DrawStatus(Rect rect)
		{
			float buttonWidth = busy ? 84f : 0f;
			GUI.Label(new Rect(rect.x, rect.y, rect.width - buttonWidth, 32f), status, ReSekaiGui.SmallLine);
			if (!busy)
			{
				return;
			}
			if (GUI.Button(new Rect(rect.xMax - 78f, rect.y - 2f, 78f, 34f), "取消", ReSekaiGui.ButtonStyle))
			{
				cts?.Cancel();
			}
			ReSekaiGui.Fill(new Rect(rect.x, rect.yMax - 5f, rect.width, 4f), new Color(1f, 1f, 1f, 0.12f));
			ReSekaiGui.Fill(new Rect(rect.x, rect.yMax - 5f, rect.width * Mathf.Clamp01(progress), 4f), new Color(0.2f, 0.75f, 0.75f, 1f));
		}

		private void DrawList(Rect rect)
		{
			GUI.Box(rect, GUIContent.none, ReSekaiGui.Panel);
			Rect inner = new Rect(rect.x + 10f, rect.y + 10f, rect.width - 20f, rect.height - 20f);
			bool enabled = GUI.enabled;
			GUI.enabled = enabled && ready && !busy;
			GUI.Label(new Rect(inner.x, inner.y, 50f, 34f), "搜索", ReSekaiGui.Label);
			search = GUI.TextField(new Rect(inner.x + 54f, inner.y, inner.width - 54f, 34f), search ?? string.Empty, 40);
			Rect scrollRect = new Rect(inner.x, inner.y + 42f, inner.width, inner.height - 42f);
			IEnumerable<MasterMusicAll> shown = musics;
			if (!string.IsNullOrEmpty(search))
			{
				shown = shown.Where(m => (m.music.title ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 || m.id.ToString() == search);
			}
			List<MasterMusicAll> rows = shown.ToList();
			const float rowHeight = 36f;
			listScroll = ReSekaiGui.DragScroll(10, scrollRect, listScroll);
			Rect view = new Rect(0f, 0f, scrollRect.width - 16f, rows.Count * rowHeight);
			listScroll = GUI.BeginScrollView(scrollRect, listScroll, view);
			int first = Mathf.Max(0, (int)(listScroll.y / rowHeight) - 1);
			int last = Mathf.Min(rows.Count, first + (int)(scrollRect.height / rowHeight) + 3);
			for (int i = first; i < last; i++)
			{
				MasterMusicAll m = rows[i];
				bool on = m.id == musicId;
				if (GUI.Button(new Rect(0f, i * rowHeight, view.width, rowHeight - 2f), $"{m.id}  {m.music.title}", on ? ReSekaiGui.ListItemOn : ReSekaiGui.ListItem) && !on)
				{
					SelectMusic(m.id);
				}
			}
			GUI.EndScrollView();
			GUI.enabled = enabled;
		}

		private void DrawDetail(Rect rect)
		{
			GUI.Box(rect, GUIContent.none, ReSekaiGui.Panel);
			Rect inner = new Rect(rect.x + 12f, rect.y + 10f, rect.width - 24f, rect.height - 20f);
			const float footer = 52f;
			Rect scrollRect = new Rect(inner.x, inner.y, inner.width, inner.height - footer);
			MasterMusicAll music = Current;
			bool enabled = GUI.enabled;
			GUI.enabled = enabled && ready && !busy;
			detailScroll = ReSekaiGui.DragScroll(20, scrollRect, detailScroll);
			GUILayout.BeginArea(scrollRect);
			detailScroll = GUILayout.BeginScrollView(detailScroll);
			if (music == null)
			{
				GUILayout.Label(ready ? "选择左边的歌曲" : "同步完成后可用", ReSekaiGui.Label);
			}
			else
			{
				GUILayout.Label(music.music.title, ReSekaiGui.Title);
				if (HasBothMusicTypes(music))
				{
					GUILayout.Label("MV 成员版本（游戏的「楽曲の初期設定」）", ReSekaiGui.Label);
					GUILayout.BeginHorizontal();
					DefaultMusicType type = MusicType;
					if (ReSekaiGui.Toggle("セカイver.", type == DefaultMusicType.sekai) && type != DefaultMusicType.sekai)
					{
						SetMusicType(DefaultMusicType.sekai);
					}
					if (ReSekaiGui.Toggle("オリジナルver.", type == DefaultMusicType.original_music) && type != DefaultMusicType.original_music)
					{
						SetMusicType(DefaultMusicType.original_music);
					}
					GUILayout.EndHorizontal();
					GUILayout.Space(6f);
				}
				GUILayout.Label("演唱版本（含 cover / Another Vocal）", ReSekaiGui.Label);
				foreach (MasterMusicVocal v in (music.musicVocals ?? new MasterMusicVocal[0]).OrderBy(v => v.seq))
				{
					if (ReSekaiGui.Toggle(VocalName(v), v.id == vocalId) && v.id != vocalId)
					{
						vocalId = v.id;
						PlayerPrefs.SetInt(PrefVocal, vocalId);
						PlayerPrefs.Save();
					}
				}
				GUILayout.Space(8f);
				originalMember = ReSekaiGui.Check("原版成员（用 MV 自带的角色和服装，不用下面的位置）", originalMember);
				GUILayout.Space(4f);
				GUILayout.Label(originalMember ? "位置（原版成员开着时不用于模型）" : "位置：角色和服装", ReSekaiGui.Label);
				DrawSlots();
				GUILayout.Space(6f);
				if (ReSekaiGui.Btn("恢复原版成员到位置"))
				{
					MVDeck.SetOriginalMembers(musicId);
				}
			}
			GUILayout.EndScrollView();
			GUILayout.EndArea();
			bool canPlay = ready && !busy && music != null && vocalId != 0;
			GUI.enabled = enabled && canPlay;
			if (GUI.Button(new Rect(inner.x, inner.yMax - 48f, inner.width, 46f), "▶ 播放 3D MV", ReSekaiGui.Primary))
			{
				string error = Play();
				if (error != null) status = error;
			}
			GUI.enabled = enabled;
		}

		private void DrawSlots()
		{
			MVOnlyDeckCharacterLocalData[] slots = MVDeck.Slots;
			MVOnlyDeckCostumeLocalData[] costumes = MVDeck.Costumes;
			int count = MVDeck.SlotCount(musicId);
			for (int i = 0; i < count && i < slots.Length; i++)
			{
				MVOnlyDeckCharacterLocalData slot = slots[i];
				MasterGameCharacter c = slot.characterId != 0 ? Master.GetMasterGameCharacter(slot.characterId) : null;
				string costumeText = string.Empty;
				if (i < costumes.Length && costumes[i].bodyCostume3dId != 0)
				{
					MasterCostume3D body = Master.GetMasterCostume3D(costumes[i].bodyCostume3dId);
					costumeText = body != null ? "  ·  " + body.name : string.Empty;
				}
				GUILayout.BeginHorizontal();
				string unitText = c != null && c.SupportUnitType == SupportUnitType.full ? $"（{UnitName(CP.TextUtility.StringToEnum(slot.unit, UnitType.none))}）" : string.Empty;
				GUILayout.Label($"{i + 1}. {(c == null ? "空" : CharacterName(c))}{unitText}{costumeText}", ReSekaiGui.Line, GUILayout.ExpandWidth(true), GUILayout.Height(36f));
				if (ReSekaiGui.Btn("换角色", 84f))
				{
					pickSlot = i;
					pickCharacter = null;
					pickerScroll = Vector2.zero;
				}
				bool e = GUI.enabled;
				GUI.enabled = e && c != null;
				if (ReSekaiGui.Btn("换装", 64f))
				{
					OpenCostume(i);
				}
				GUI.enabled = e;
				GUILayout.EndHorizontal();
			}
		}

		private void DrawPicker(Rect area)
		{
			ReSekaiGui.Fill(ReSekaiGui.Full, new Color(0f, 0f, 0f, 0.6f));
			float w = Mathf.Min(area.width - 20f, 720f), h = Mathf.Min(area.height - 20f, 560f);
			Rect box = new Rect(area.center.x - w * 0.5f, area.center.y - h * 0.5f, w, h);
			GUI.Box(box, GUIContent.none, ReSekaiGui.Panel);
			Rect inner = new Rect(box.x + 14f, box.y + 12f, box.width - 28f, box.height - 24f);
			GUI.Label(new Rect(inner.x, inner.y, inner.width - 90f, 34f),
				pickCharacter == null ? $"位置 {pickSlot + 1}：选角色" : $"{CharacterName(pickCharacter)}：选团体版本", ReSekaiGui.Title);
			if (GUI.Button(new Rect(inner.xMax - 84f, inner.y, 84f, 34f), "关闭", ReSekaiGui.ButtonStyle))
			{
				ClosePicker();
				return;
			}
			Rect scrollRect = new Rect(inner.x, inner.y + 44f, inner.width, inner.height - 44f);
			pickerScroll = ReSekaiGui.DragScroll(30, scrollRect, pickerScroll);
			GUILayout.BeginArea(scrollRect);
			pickerScroll = GUILayout.BeginScrollView(pickerScroll);
			if (pickCharacter == null)
			{
				List<MasterGameCharacter> characters = Master.GetMasterGameCharacterList().OrderBy(c => c.id).ToList();
				int perRow = Mathf.Max(2, (int)(scrollRect.width / 150f));
				for (int i = 0; i < characters.Count; i += perRow)
				{
					GUILayout.BeginHorizontal();
					for (int j = i; j < i + perRow && j < characters.Count; j++)
					{
						if (ReSekaiGui.Btn(CharacterName(characters[j]), (scrollRect.width - 24f) / perRow - 4f, 40f))
						{
							PickCharacter(characters[j]);
						}
					}
					GUILayout.EndHorizontal();
				}
			}
			else
			{
				foreach (UnitType unit in MVDeck.Units(pickCharacter))
				{
					if (ReSekaiGui.Btn(UnitName(unit), 0f, 40f))
					{
						ApplyPick(pickCharacter, unit);
						break;
					}
				}
			}
			GUILayout.EndScrollView();
			GUILayout.EndArea();
		}

		private void ClearDownloads()
		{
			confirmClear = false;
			ReSekaiCacheGui.CleanNow(() => CP.SingletonMonoBehaviour<AssetBundleManager>.Instance.ClearCache());
			status = "已清理下载缓存";
		}

		private static void DrawConfirm(string text, Action onYes, Action onNo)
		{
			ReSekaiGui.Fill(ReSekaiGui.Full, new Color(0f, 0f, 0f, 0.6f));
			Rect area = ReSekaiGui.Area;
			Rect box = new Rect(area.center.x - 180f, area.center.y - 70f, 360f, 140f);
			GUI.Box(box, GUIContent.none, ReSekaiGui.Panel);
			GUI.Label(new Rect(box.x + 16f, box.y + 14f, box.width - 32f, 50f), text, ReSekaiGui.Title);
			if (GUI.Button(new Rect(box.x + 16f, box.yMax - 54f, 150f, 40f), "确定", ReSekaiGui.Primary))
			{
				onYes();
			}
			if (GUI.Button(new Rect(box.xMax - 166f, box.yMax - 54f, 150f, 40f), "取消", ReSekaiGui.ButtonStyle))
			{
				onNo();
			}
		}
	}
}
