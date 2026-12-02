using System;

using Sekai.Extensions;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Sekai.LivePerformance
{
	[global::System.SerializableAttribute]
	public class MovieFadeMixerBehaviour : global::UnityEngine.Playables.PlayableBehaviour
	{
		

		private global::UnityEngine.Timeline.TimelineClip[] targetClips;

		private MovieFadeClip[] targetMovieFadeClips;

		

		public override void ProcessFrame(global::UnityEngine.Playables.Playable playable, global::UnityEngine.Playables.FrameData info, object playerData)
		{
			base.ProcessFrame(playable, info, playerData);
			
			MovieFadeClip[] array = targetMovieFadeClips;
			if (array == null)
			{
				return;
			}
			int num = array.Length;
			if (num < 1)
			{
				return;
			}
			long num2 = 0L;
			int num3 = 0;
			float num4 = 0f;
			while (true)
			{
				MovieFadeClip movieFadeClip = array[(nint)num2];
				if (!(movieFadeClip == null))
				{
					num4 += playable.GetInputWeight(num3) * movieFadeClip.Behaviour.data.movieFade;
				}
				if ((uint)num + -1L == num2)
				{
					break;
				}
				array = targetMovieFadeClips;
				num2++;
				num3++;
			}
			
		}
	}
}
