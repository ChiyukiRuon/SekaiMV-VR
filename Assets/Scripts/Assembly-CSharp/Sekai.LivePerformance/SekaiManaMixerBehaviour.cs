using System;
using System.Collections;
using System.Runtime.CompilerServices;
using CP.Extensions;
using CriWare;
using CriWare.CriMana;

using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Sekai.LivePerformance
{
	[global::System.SerializableAttribute]
	public class SekaiManaMixerBehaviour : global::UnityEngine.Playables.PlayableBehaviour
	{
		private enum MovieMixerState
		{
			Playing,
			Stopped,
			Seeking
		}

		private enum ClipState
		{
			Idle,
			Play,
			Seek
		}

		internal global::UnityEngine.Playables.PlayableDirector m_PlayableDirector;

		internal SekaiManaTrack m_track;

		internal global::UnityEngine.Timeline.TimelineClip[] m_clips;

		

		internal global::UnityEngine.Texture gridTexture;

		internal global::UnityEngine.Vector2 gridTiling = global::UnityEngine.Vector2.one;

		private static double cPreloadTimeSec = 1.0;

		private global::System.Guid? m_lastClipId;

		private global::System.Guid? m_preloadClipId;

		private bool preparingClip;

		private bool releaseMaterial;

		private bool m_seekRequested;

		private readonly string[] _movieAssetNames = new string[2];

		private readonly string[] _movieAssetFilePaths = new string[2];

		public static bool EnableMoviePreloadInTimeline = false;

		private MovieMixerState m_movieMixerState = MovieMixerState.Stopped;

		private static bool IsEditMode => false;

		public void RequestSeekReset()
		{
			m_seekRequested = true;
		}

		private bool PlayMovie(SekaiManaClip clipAsset, int startFrame)
		{
			
			global::System.Action<int, string, global::CriWare.CriManaMovieMaterial> onProcess;
			
			if ((uint)startFrame >> 31 << 31 == 0)
			{
				
				{
					return false;
				}
				if (clipAsset == null)
				{
					return false;
				}
				PauseMovieIfNotPaused();
				SekaiManaClip sekaiManaClip2 = clipAsset;
				if (sekaiManaClip2 is null)
				{
					throw new global::System.NullReferenceException();
				}
				if (((global::System.Guid?)m_lastClipId).HasValue)
				{
					if (!(sekaiManaClip2.guid != ((global::System.Guid?)m_lastClipId).GetValueOrDefault()))
					{
						if (!preparingClip)
						{
							goto IL_04a4;
						}
						
						onProcess = (int id, string assetName, global::CriWare.CriManaMovieMaterial manaMovieMaterial) =>
						{
							if (!assetName.IsNullOrEmpty())
							{
								manaMovieMaterial.player.PrepareForRendering();
							}
						};
						
					}
					sekaiManaClip2 = clipAsset;
				}
				ChangeClipAssetOnPlayMovie(sekaiManaClip2, startFrame);
				if (!preparingClip)
				{
					goto IL_04a4;
				}
				return false;
			}
			return false;
			IL_04a4:
			bool startCalled = false;
			
			if (!startCalled)
			{
				return false;
			}
			preparingClip = false;
			return true;
			
			clipAsset.ReleaseMovieMaterial();
			
			return true;
		}

		private void PauseMovieIfNotPaused()
		{
			
		}

		private void ChangeClipAssetOnPlayMovie(SekaiManaClip clipAsset, int startFrame)
		{
			{
				PrepareClip(clipAsset, startFrame);
			}
			global::System.Guid guid = clipAsset.guid;
			global::System.Guid? guid2 = null;
			m_lastClipId = guid;
		}

		private void PrepareClip(SekaiManaClip clipAsset, int startFrame)
		{
			string[] movieAssetFilePaths = GetMovieAssetFilePaths(clipAsset);
			string[] movieAssetNames = GetMovieAssetNames(clipAsset);
			
			preparingClip = true;
		}

		private void SeekStartFrame(SekaiManaClip clipAsset, int startFrame)
		{
			
		}

		private bool PauseMovie()
		{
			
			{
				
				m_lastClipId = null;
			}
			
		 return default; }

		private bool SwapMovieMaterial()
		{
			{
				{
					return false;
				}
				
				return true;
			}
			return false;
		}

		public override void ProcessFrame(global::UnityEngine.Playables.Playable playable, global::UnityEngine.Playables.FrameData info, object playerData)
		{
			
			int inputCount = playable.GetInputCount();
			if (playerData == null || inputCount < 1)
			{
				return;
			}
			if (IsNoneWeight(playable))
			{
				m_track.UnbindMovieMaterial();
				return;
			}
			
			double time = m_PlayableDirector.time;
			global::UnityEngine.Timeline.TimelineClip currentClip = GetCurrentClip(time);
			ClipState clipState = GetClipState(time);
			SekaiManaClip sekaiManaClip;
			if (clipState != ClipState.Idle)
			{
				if (currentClip != null)
				{
					UnityEngine.Object asset = currentClip.asset;
					sekaiManaClip = ((asset is null) ? null : (asset as SekaiManaClip));
					if (sekaiManaClip == null)
					{
						global::UnityEngine.Debug.LogWarning("[CRIWARE] Timeline / Mana: null clip");
						return;
					}
					bool flag = IsEmptyMovieClip(sekaiManaClip);
					bool flag2 = releaseMaterial;
					if (flag)
					{
						if (!flag2)
						{
							releaseMaterial = true;
							sekaiManaClip.ReleaseMovieMaterial();
							return;
						}
					}
					else if (!flag2)
					{
						goto IL_027c;
					}
					releaseMaterial = false;
					goto IL_027c;
				}
				global::UnityEngine.Debug.LogWarning("[CRIWARE] Timeline / Mana: null clip");
				return;
			}
			sekaiManaClip = null;
			goto IL_02ca;
			IL_027c:
			if (EnableMoviePreloadInTimeline)
			{
				PreloadNextClipMovie(time);
			}
			IL_02ca:
			switch (m_movieMixerState)
			{
			case MovieMixerState.Stopped:
				StateProcessStopped(time, clipState, currentClip, sekaiManaClip);
				break;
			case MovieMixerState.Seeking:
				StateProcessSeeking(0.0, clipState, sekaiManaClip);
				break;
			case MovieMixerState.Playing:
				StateProcessPlaying(time, clipState, currentClip, sekaiManaClip);
				break;
			}
			UpdateMovieMaterialInEditorMode();
		}

		private void PreloadNextClipMovie(double frameTime)
		{
			global::UnityEngine.Timeline.TimelineClip nextClip = GetNextClip(frameTime);
			if (nextClip == null)
			{
				return;
			}
			UnityEngine.Object asset = nextClip.asset;
			SekaiManaClip nextClipAsset;
			if (asset is not null)
			{
				nextClipAsset = asset as SekaiManaClip;
				if (asset is SekaiManaClip)
				{
					SekaiManaClip sekaiManaClip = asset as SekaiManaClip;
				}
			}
			else
			{
				nextClipAsset = null;
			}
			
			SekaiManaClip sekaiManaClip2 = nextClipAsset;
			if (sekaiManaClip2 is null)
			{
				throw new global::System.NullReferenceException();
			}
			if (((global::System.Guid?)m_preloadClipId).HasValue)
			{
				if (!(((global::System.Guid?)m_preloadClipId).GetValueOrDefault() != sekaiManaClip2.guid))
				{
					return;
				}
				sekaiManaClip2 = nextClipAsset;
			}
			string[] nextMovieAssetFilePaths = GetMovieAssetFilePaths(sekaiManaClip2);
			string[] nextMovieAssetNames = GetMovieAssetNames(nextClipAsset);
			global::System.Guid guid = nextClipAsset.guid;
			global::System.Guid? guid2 = null;
			m_preloadClipId = guid;
			
		}

		private void UpdateMovieMaterialInEditorMode()
		{
			global::System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(SekaiManaMixerBehaviour).TypeHandle);
		}

		private void StateProcessStopped(double frameTime, ClipState clipState, global::UnityEngine.Timeline.TimelineClip activeClip, SekaiManaClip clipAsset)
		{
			if (clipState == ClipState.Idle)
			{
				return;
			}
			
			if (SwapMovieMaterial())
			{
				m_lastClipId = null;
				string[] movieAssetNames = GetMovieAssetNames(clipAsset);
				
			}
			if (IsEmptyMovieClip(clipAsset))
			{
				return;
			}
			int seekFrame = clipAsset.GetSeekFrame(frameTime - activeClip.start, clipAsset.m_loopWithinClip);
			double frameRate = clipAsset.FrameRate;
			double num = cPreloadTimeSec;
			if ((uint)seekFrame >> 31 << 31 != 0)
			{
				uint num2 = 0u;
				int num3;
				if (num * frameRate == double.PositiveInfinity)
				{
					num3 = int.MinValue;
				}
				else
				{
					double num4 = num * frameRate;
					num3 = ((num4 == num4) ? ((!(num4 < 2147483648.0)) ? int.MaxValue : ((num4 > -2147483648.0) ? ((int)num4) : int.MinValue)) : 0);
				}
				if (seekFrame >= (int)num2 - num3)
				{
					if (((global::System.Guid?)m_lastClipId).HasValue)
					{
						global::System.Guid valueOrDefault = ((global::System.Guid?)m_lastClipId).GetValueOrDefault();
						
					}
					PrepareClip(clipAsset, 0);
					global::System.Guid guid = clipAsset.guid;
					global::System.Guid? guid2 = null;
					m_lastClipId = guid;
				}
			}
			IL_037f:
			if (PlayMovie(clipAsset, seekFrame))
			{
				m_movieMixerState = (MovieMixerState)((((clipState != ClipState.Play) ? 1 : 0) & 1) << 1);
				m_seekRequested = false;
			}
		}

		private void StateProcessPlaying(double frameTime, ClipState clipState, global::UnityEngine.Timeline.TimelineClip activeClip, SekaiManaClip clipAsset)
		{
			if (m_seekRequested)
			{
				m_seekRequested = false;
				m_lastClipId = null;
			}
			if (clipState == ClipState.Play)
			{
				if (clipAsset is null)
				{
					throw new global::System.NullReferenceException();
				}
				if (((global::System.Guid?)m_lastClipId).HasValue)
				{
					global::System.Guid valueOrDefault = ((global::System.Guid?)m_lastClipId).GetValueOrDefault();
					if (!(clipAsset.guid != valueOrDefault))
					{
						
						return;
					}
				}
				bool flag = PauseMovie();
				if (clipState == ClipState.Play && flag)
				{
					ChangePlayingClip(frameTime, activeClip, clipAsset);
				}
			}
			else
			{
				PauseMovie();
			}
		}

		private void PlayMovieInPreparingClip(global::UnityEngine.Timeline.TimelineClip activeClip)
		{
			UnityEngine.Object asset = activeClip.asset;
			SekaiManaClip clip;
			if (asset is not null)
			{
				clip = asset as SekaiManaClip;
				if (asset is SekaiManaClip)
				{
					SekaiManaClip sekaiManaClip = asset as SekaiManaClip;
				}
			}
			else
			{
				clip = null;
			}
			
			preparingClip = false;
		}

		public void SetUpManaMaterial(global::UnityEngine.Timeline.TimelineClip clip)
		{
			UnityEngine.Object asset = clip.asset;
			SekaiManaClip clipAsset;
			if (asset is not null)
			{
				clipAsset = asset as SekaiManaClip;
				if (asset is SekaiManaClip)
				{
					SekaiManaClip sekaiManaClip = asset as SekaiManaClip;
				}
			}
			else
			{
				clipAsset = null;
			}
			if (clipAsset == null)
			{
				return;
			}
			
		}

		private void ChangePlayingClip(double frameTime, global::UnityEngine.Timeline.TimelineClip activeClip, SekaiManaClip clipAsset)
		{
			if (SwapMovieMaterial())
			{
				OnSwapMovieMaterial(frameTime, activeClip, clipAsset);
				return;
			}
			
			clipAsset.ReleaseMovieMaterial();
			m_movieMixerState = MovieMixerState.Stopped;
		}

		private void OnSwapMovieMaterial(double frameTime, global::UnityEngine.Timeline.TimelineClip activeClip, SekaiManaClip clipAsset)
		{
			if (IsDifferentAssetName(clipAsset))
			{
				
				clipAsset.ReleaseMovieMaterial();
				m_movieMixerState = MovieMixerState.Stopped;
			}
			else
			{
				PlayMovie(clipAsset, clipAsset.GetSeekFrame(frameTime - activeClip.start, clipAsset.m_loopWithinClip));
			}
		}

		private bool IsDifferentAssetName(SekaiManaClip clipAsset)
		{
			bool differentAssetName = false;
			string[] movieAssetNames = GetMovieAssetNames(clipAsset);
			
			return differentAssetName;
		}

		private void ReplaceFirstMovieInfo(SekaiManaClip clipAsset)
		{
			
		}

		private void StateProcessSeeking(double frameTime, ClipState clipState, SekaiManaClip clipAsset)
		{
			if (clipState != ClipState.Play)
			{
				if (clipState == ClipState.Seek)
				{
					if (clipAsset is null)
					{
						throw new global::System.NullReferenceException();
					}
					if (((global::System.Guid?)m_lastClipId).HasValue)
					{
						global::System.Guid valueOrDefault = ((global::System.Guid?)m_lastClipId).GetValueOrDefault();
						if (clipAsset.guid == valueOrDefault)
						{
							
							return;
						}
					}
				}
				if (PauseMovie())
				{
					m_movieMixerState = MovieMixerState.Stopped;
				}
			}
			else
			{
				m_movieMixerState = MovieMixerState.Playing;
			}
		}

		private string[] GetMovieAssetFilePaths(SekaiManaClip sekaiManaClip)
		{
			_movieAssetFilePaths[0] = sekaiManaClip.GetFilePath();
			_movieAssetFilePaths[1] = sekaiManaClip.GetFilePathSecond();
			return _movieAssetFilePaths;
		}

		private string[] GetMovieAssetNames(SekaiManaClip sekaiManaClip)
		{
			_movieAssetNames[0] = sekaiManaClip.m_movieAssetName;
			_movieAssetNames[1] = sekaiManaClip.m_movieAssetNameSecond;
			return _movieAssetNames;
		}

		private bool IsEmptyMovieClip(SekaiManaClip sekaiManaClip)
		{
			if (string.IsNullOrEmpty(sekaiManaClip.m_movieAssetName))
			{
				return string.IsNullOrEmpty(sekaiManaClip.m_movieAssetNameSecond);
			}
			return false;
		}

		private ClipState GetClipState(double frameTime)
		{
			if (GetCurrentClip(frameTime) == null)
			{
				return ClipState.Idle;
			}
			global::UnityEngine.Playables.PlayState state = m_PlayableDirector.state;
			if (state == global::UnityEngine.Playables.PlayState.Playing)
			{
				return (ClipState)state;
			}
			return ClipState.Idle;
		}

		private global::UnityEngine.Timeline.TimelineClip GetNextClip(double frameTime)
		{
			global::UnityEngine.Timeline.TimelineClip currentClip = GetCurrentClip(frameTime);
			global::UnityEngine.Timeline.TimelineClip result;
			if (currentClip != null)
			{
				global::UnityEngine.Timeline.TimelineClip[] clips = m_clips;
				if (clips.Length < 1)
				{
					result = null;
				}
				else
				{
					long num = 0L;
					double num2 = double.PositiveInfinity;
					result = null;
					while (true)
					{
						global::UnityEngine.Timeline.TimelineClip timelineClip = clips[(nint)num];
						if (currentClip != timelineClip && !(currentClip.start > timelineClip.start))
						{
							UnityEngine.Object asset = timelineClip.asset;
							if (!IsEmptyMovieClip((asset is null || !(asset is SekaiManaClip)) ? null : (asset as SekaiManaClip)))
							{
								double start = timelineClip.start;
								double end = currentClip.end;
								if (num2 > start - end)
								{
									num2 = start - end;
									result = timelineClip;
								}
							}
						}
						if (num + 1L >= clips.Length)
						{
							break;
						}
						num++;
					}
				}
			}
			else
			{
				result = null;
			}
			return result;
		}

		private global::UnityEngine.Timeline.TimelineClip GetCurrentClip(double frameTime)
		{
			global::UnityEngine.Timeline.TimelineClip[] clips = m_clips;
			global::UnityEngine.Timeline.TimelineClip timelineClip;
			if (clips.Length >= 1)
			{
				long num = 0L;
				int num2 = 0;
				while (true)
				{
					timelineClip = clips[(nint)num];
					if (timelineClip.start < frameTime && timelineClip.end > frameTime)
					{
						break;
					}
					if (num2 + 1 < clips.Length)
					{
						num = (uint)(num2 + 1);
						num2++;
						continue;
					}
					timelineClip = null;
					break;
				}
			}
			else
			{
				timelineClip = null;
			}
			return timelineClip;
		}

		private global::System.Collections.IEnumerator seekPlaybackEnumerator()
		{
			SekaiManaMixerBehaviour sekaiManaMixerBehaviour = this;
			
			bool wait = false;
			
			if (wait)
			{
				yield return 0;
			}
		}

		public override void OnBehaviourPlay(global::UnityEngine.Playables.Playable playable, global::UnityEngine.Playables.FrameData info)
		{
			base.OnBehaviourPlay(playable, info);
			{
				
			}
		}

		public override void OnBehaviourPause(global::UnityEngine.Playables.Playable playable, global::UnityEngine.Playables.FrameData info)
		{
			base.OnBehaviourPause(playable, info);
			{
				
			}
		}

		public override void OnGraphStart(global::UnityEngine.Playables.Playable playable)
		{
			base.OnGraphStart(playable);
			global::System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(SekaiManaMixerBehaviour).TypeHandle);
		}

		public override void OnGraphStop(global::UnityEngine.Playables.Playable playable)
		{
			base.OnGraphStop(playable);
			global::System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(SekaiManaMixerBehaviour).TypeHandle);
		}

		public override void OnPlayableCreate(global::UnityEngine.Playables.Playable playable)
		{
			base.OnPlayableCreate(playable);
			m_lastClipId = null;
			m_movieMixerState = MovieMixerState.Stopped;
		}

		public override void OnPlayableDestroy(global::UnityEngine.Playables.Playable playable)
		{
			base.OnPlayableDestroy(playable);
			PauseMovie();
		}

		private bool IsNoneWeight(global::UnityEngine.Playables.Playable playable)
		{
			global::UnityEngine.Timeline.TimelineClip[] clips = m_clips;
			if (clips != null)
			{
				int num = clips.Length;
				if (num == 0)
				{
					return true;
				}
				if (num < 1)
				{
					return true;
				}
				int num2 = 0;
				float num3 = 0f;
				float inputWeight;
				while (true)
				{
					inputWeight = playable.GetInputWeight(num2);
					if (num2 + 1 >= m_clips.Length)
					{
						break;
					}
					num2++;
					num3 += inputWeight;
				}
				return !(num3 + inputWeight > 0f);
			}
			return true;
		}
	}
}
