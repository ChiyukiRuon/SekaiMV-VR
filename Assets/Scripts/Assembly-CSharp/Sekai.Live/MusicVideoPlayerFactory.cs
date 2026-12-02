using CP;
using Sekai.Core;
using Sekai.Core.Live;
using UnityEngine;

namespace Sekai.Live
{
	public class MusicVideoPlayerFactory
	{
		private static Background3DPlayer CreateBackground3DPlayer(global::Sekai.Core.MusicVideoData mvData, global::UnityEngine.Transform root)
		{
			global::UnityEngine.GameObject gameObject = global::UnityEngine.Resources.Load<global::UnityEngine.GameObject>("Live/View/Background3DPlayer");
			if (gameObject == null)
			{
				global::CP.LogUtility.LogError("Background3DPlayerのロードに失敗しました");
			}
			return global::CP.GameObjectUtility.Instantiate(gameObject, root, $"Background3DPlayer_ID{mvData.Id}").GetComponent<Background3DPlayer>();
		}

		public static Background3DPlayer CreateMain(global::UnityEngine.Transform root, global::Sekai.Core.MusicVideoData mvData)
		{
			Background3DPlayer background3DPlayer = CreateBackground3DPlayer(mvData, root);
			background3DPlayer.Setup(isCreateNode: true, mvData);
			return background3DPlayer;
		}

		public static Background3DPlayer CreateCutIn(global::UnityEngine.Transform root, int cutInOrder, global::Sekai.Core.MusicVideoData mvData)
		{
			Background3DPlayer background3DPlayer = CreateBackground3DPlayer(mvData, root);
			background3DPlayer.Setup(global::Sekai.Core.Live.CutInFlags.IsCutInActive(cutInOrder), mvData);
			return background3DPlayer;
		}
	}
}
