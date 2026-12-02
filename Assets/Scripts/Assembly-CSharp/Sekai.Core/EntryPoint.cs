using CP;
using Cysharp.Threading.Tasks;
using Sekai.Core.Live;


using UnityEngine;

namespace Sekai.Core
{
	public class EntryPoint : global::UnityEngine.MonoBehaviour
	{
		private static PlayMode playMode;

		public static PlayMode PlayMode
		{
			get
			{
				return playMode;
			}
			set
			{
				playMode = value;
			}
		}

		private void Awake()
		{
			CreateController().Forget();
		}

		private async global::Cysharp.Threading.Tasks.UniTask<global::Sekai.Core.BaseController> CreateController()
		{
			await global::Cysharp.Threading.Tasks.UniTask.WaitUntil(() => (uint)(ShaderPreloader.Status + -1) > 1u);
			ShaderPreloader.SetupLoadingStatus(ShaderPreloader.PreloadStatus.None);
			global::Sekai.SceneTransitionLoadingIndicator sceneTransitionLoadingIndicator = global::UnityEngine.Object.FindObjectOfType<global::Sekai.SceneTransitionLoadingIndicator>();
			if (sceneTransitionLoadingIndicator != null)
			{
				global::CP.GameObjectUtility.Destroy(sceneTransitionLoadingIndicator.gameObject);
			}
			PlayMode playMode = EntryPoint.playMode;
			BaseController result;
			if ((uint)(playMode + -1) <= 8u)
			{
				// SekaiMV: only the MusicVideo arm of the game's switch is kept (the other controllers are cropped).
				// The decompiled switch is on (playMode - 1), so the label TutorialLive (1) is PlayMode.MusicVideo (2).
				result = (playMode + -1) switch
				{
					PlayMode.TutorialLive => gameObject.AddComponent<global::Sekai.Core.Live.MusicVideoController>(), 
					_ => null, 
				};
			}
			else
			{
				global::CP.LogUtility.LogError("シーン読み込み失敗");
				result = null;
			}
			return result;
		}
	}
}
