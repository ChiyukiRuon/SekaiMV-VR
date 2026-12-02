using System;

using UnityEngine.Playables;

namespace Sekai.LivePerformance
{
	public class PenlightMixerBehaviour : global::UnityEngine.Playables.PlayableBehaviour
	{
		private global::System.Action<global::Sekai.LivePerformance.PenlightBehaviour.EventData> onBeginDelegate;

		

		public override void OnGraphStart(global::UnityEngine.Playables.Playable playable)
		{
			base.OnGraphStart(playable);
			if (onBeginDelegate == null)
			{
				onBeginDelegate = (PenlightBehaviour.EventData eventData) =>
				{
					
				};
			}
			if (playable.GetInputCount() < 1)
			{
				return;
			}
			int num = 0;
			while (true)
			{
				((global::UnityEngine.Playables.ScriptPlayable<global::Sekai.LivePerformance.PenlightBehaviour>)playable.GetInput(num)).GetBehaviour().Setup(onBeginDelegate);
				if (num + 1 >= playable.GetInputCount())
				{
					break;
				}
				num++;
			}
		}
	}
}
