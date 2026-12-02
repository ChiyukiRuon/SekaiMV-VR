using System;
using System.Collections.Generic;
using System.Linq;
using CP;


using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Sekai.Core.VirtualLive
{
	public class MasterOfCeremonyTimelineManager
	{
		private static readonly int MaxCharacterCount = 6;

		

		private global::UnityEngine.Transform root;

		private global::UnityEngine.Playables.PlayableDirector playableDirector;

		private int?[] spawnCharacterIds = new int?[MaxCharacterCount];

		

		

		

		

		private global::UnityEngine.Timeline.TimelineAsset timeline;

		public global::UnityEngine.Playables.PlayState PlayState => playableDirector.state;

		

		public void SetTimelineAsset(global::UnityEngine.Timeline.TimelineAsset timelineAsset)
		{
			playableDirector.playableAsset = timelineAsset;
			timeline = timelineAsset;
		}

		public void Play(float time = 0f)
		{
			playableDirector.Pause();
			
			
			
			
			SetOffset(time);
			playableDirector.time = time;
			playableDirector.Play();
		}

		public void Stop()
		{
			playableDirector.Stop();
		}

		private void SetOffset(float time)
		{
			foreach (global::UnityEngine.Timeline.TrackAsset item in timeline.GetOutputTracks().ToList())
			{
				
				foreach (global::UnityEngine.Timeline.TimelineClip clip in item.GetClips())
				{
					UnityEngine.Object asset = clip.asset;
					
					{
						
					}
				}
			}
		}

		public void UnLoad()
		{
			
			
			
			for (long num = 0L; num < MaxCharacterCount; num++)
			{
				
				spawnCharacterIds[(nint)num] = null;
				
			}
			
			
			
			
			
			
		}

		private int GetSpawnCharacterIndex(int character3dId)
		{
			int?[] array = spawnCharacterIds;
			long num = 0L;
			int num2 = 0;
			while (true)
			{
				int num3 = array.Length;
				if (num < num3)
				{
					if (((int?)array[(nint)num]).HasValue)
					{
						if (array[(nint)num].Value == character3dId)
						{
							break;
						}
						array = spawnCharacterIds;
					}
					num++;
					num2++;
					continue;
				}
				if (num3 >= 1)
				{
					long num4 = 0L;
					num2 = 0;
					while (true)
					{
						if (!((int?)array[(nint)num4]).HasValue)
						{
							return num2;
						}
						if (num3 == num2 + 1)
						{
							break;
						}
						num4 = (uint)(num2 + 1);
						num2++;
					}
					global::CP.LogUtility.LogError("表示キャラクター上限を超えています.");
					num2 = 0;
				}
				else
				{
					global::CP.LogUtility.LogError("表示キャラクター上限を超えています.");
					num2 = 0;
				}
				break;
			}
			return num2;
		}

		public void SpawnCharacter(int character3dId)
		{
			
		}

		public void SetupCharacter(int characterId)
		{
			
			
			
			
			
			
			
			
			
		}

		public void UnspawnCharacter(int character3dId)
		{
			int spawnCharacterIndex = GetSpawnCharacterIndex(character3dId);
			
			
			spawnCharacterIds[spawnCharacterIndex] = null;
			
		}

		public void StopAllVoices()
		{
			
		}

		public void SetupTracks()
		{
			SetFadeTrack();
			SetEffectTrack();
			SetAudienceTrack();
			SetPenlightColorTrack();
			SetCheerTrack();
			SetGlobalSpotLightTrack();
			SetLightTrack();
			SetFadeTrack();
			SetStageObjectTrack();
			
		}

		private void SetStageObjectTrack()
		{
			
			
			
		}

		private void SetFadeTrack()
		{
			
			
			
		}

		private void SetEffectTrack()
		{
			
			
			
		}

		private void SetAudienceTrack()
		{
			
			
			
		}

		private void SetPenlightColorTrack()
		{
			
			
			
		}

		private void SetCheerTrack()
		{
			
			
			
		}

		private void SetGlobalSpotLightTrack()
		{
			
			
			
		}

		private void SetLightTrack()
		{
			
			
			
		}

		private void SetCharacterTrack(int characterId)
		{
			
			
			
			
			
			
			
			
			
			
			
			
			
			
			
		}
	}
}
