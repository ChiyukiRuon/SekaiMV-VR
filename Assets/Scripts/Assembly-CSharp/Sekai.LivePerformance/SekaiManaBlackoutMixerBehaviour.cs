using System;
using CriWare;

using UnityEngine;
using UnityEngine.Playables;

namespace Sekai.LivePerformance
{
	[global::System.SerializableAttribute]
	public class SekaiManaBlackoutMixerBehaviour : global::UnityEngine.Playables.PlayableBehaviour
	{
		private static readonly int BlackoutShaderId = global::UnityEngine.Shader.PropertyToID("_Blackout");

		private global::UnityEngine.Playables.PlayableDirector m_PlayableDirector;

		private SekaiManaTrack[] m_ManaTracks;

		

		private bool m_IsStopped;

		public void Setup(global::UnityEngine.Playables.PlayableDirector director, SekaiManaTrack[] manaTracks)
		{
			m_PlayableDirector = director;
			m_ManaTracks = manaTracks;
			m_IsStopped = false;
			if (manaTracks != null)
			{
				int num = manaTracks.Length;
				if (num == 0)
				{
					
					return;
				}
				
				int num2 = manaTracks.Length;
				if (num2 < 1)
				{
					return;
				}
				long num3 = 0L;
				uint num4 = (uint)num2;
				while (true)
				{
					if ((uint)num3 >= num4)
					{
						throw new global::System.IndexOutOfRangeException();
					}
					if (director is null)
					{
						throw new global::System.NullReferenceException();
					}
					SekaiManaTrack key = manaTracks[(nint)num3];
					
					UnityEngine.Object genericBinding = director.GetGenericBinding(key);
					
					
					if (genericBinding is not null)
					{
						
						
					}
					
					
					int num5 = manaTracks.Length;
					if (num3 + 1L >= num5)
					{
						break;
					}
					num3++;
					num4 = (uint)num5;
				}
			}
			else
			{
				
			}
		}

		public override void OnGraphStart(global::UnityEngine.Playables.Playable playable)
		{
			base.OnGraphStart(playable);
			m_IsStopped = false;
		}

		public override void ProcessFrame(global::UnityEngine.Playables.Playable playable, global::UnityEngine.Playables.FrameData info, object playerData)
		{
			if (m_IsStopped || m_PlayableDirector == null)
			{
				return;
			}
			int inputCount = playable.GetInputCount();
			float num2;
			if (inputCount >= 1)
			{
				int num = 0;
				num2 = 0f;
				while (true)
				{
					float inputWeight = playable.GetInputWeight(num);
					if (inputWeight > 0f)
					{
						SekaiManaBlackoutBehaviour behaviour = ((global::UnityEngine.Playables.ScriptPlayable<global::Sekai.LivePerformance.SekaiManaBlackoutBehaviour>)playable.GetInput(num)).GetBehaviour();
						if (behaviour != null)
						{
							num2 += inputWeight * behaviour.blackoutIntensity;
						}
					}
					if (inputCount == num + 1)
					{
						break;
					}
					num++;
				}
			}
			else
			{
				num2 = 0f;
			}
			
			
			
			
			long num4 = 0L;
			while (true)
			{
				
				
				{
					
					
				}
				
				
				
				num4++;
			}
		}

		public override void OnGraphStop(global::UnityEngine.Playables.Playable playable)
		{
			base.OnGraphStop(playable);
			m_IsStopped = true;
			if (m_PlayableDirector == null)
			{
				return;
			}
			
			
			
			
			long num2 = 0L;
			while (true)
			{
				
				
				{
					
					
				}
				
				
				
				num2++;
			}
		}
	}
}
