using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using CP;
using CriWare;

using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Sekai.LivePerformance
{
	[global::UnityEngine.Timeline.TrackClipTypeAttribute(typeof(SekaiManaClip))]
	
	[global::UnityEngine.Timeline.TrackColorAttribute(0.15f, 0.5f, 1f)]
	public class SekaiManaTrack : global::UnityEngine.Timeline.TrackAsset
	{
		public readonly global::System.Guid guid = global::System.Guid.NewGuid();

		[global::UnityEngine.SerializeField]
		private SekaiManaTrackSettings settings;

		private static global::System.Collections.Generic.Dictionary<int, global::System.Guid> bindDict = new global::System.Collections.Generic.Dictionary<int, global::System.Guid>();

		private SekaiManaMixerBehaviour behaviour;

		private IManaResolver Resolver { get; set; }

		public override global::UnityEngine.Playables.Playable CreateTrackMixer(global::UnityEngine.Playables.PlayableGraph graph, global::UnityEngine.GameObject go, int inputCount)
		{
			global::UnityEngine.Playables.ScriptPlayable<global::Sekai.LivePerformance.SekaiManaMixerBehaviour> scriptPlayable = global::UnityEngine.Playables.ScriptPlayable<global::Sekai.LivePerformance.SekaiManaMixerBehaviour>.Create(graph, inputCount);
			global::UnityEngine.Playables.PlayableDirector component = go.GetComponent<global::UnityEngine.Playables.PlayableDirector>();
			if (!(component == null))
			{
				behaviour = scriptPlayable.GetBehaviour();
				behaviour.m_PlayableDirector = component;
				behaviour.m_track = this;
				global::System.Collections.Generic.IEnumerable<global::UnityEngine.Timeline.TimelineClip> enumerable = GetClips();
				if (enumerable != null)
				{
					foreach (global::UnityEngine.Timeline.TimelineClip item in enumerable)
					{
						string movieAssetName = (item.asset as SekaiManaClip).m_movieAssetName;
						global::System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(global::System.IO.Path).TypeHandle);
						item.displayName = global::System.IO.Path.GetFileNameWithoutExtension(movieAssetName);
					}
					behaviour.m_clips = enumerable.ToArray();
					if (settings != null)
					{
						SekaiManaTrackSettings sekaiManaTrackSettings = settings;
						behaviour.gridTexture = sekaiManaTrackSettings.GridTexture;
						SekaiManaTrackSettings sekaiManaTrackSettings2 = settings;
						behaviour.gridTiling = sekaiManaTrackSettings2.GridTiling;
					}
					UnityEngine.Object genericBinding = component.GetGenericBinding(this);
					
					global::CriWare.CriManaMovieMaterial criManaMovieMaterial;
					{
						
						{
							criManaMovieMaterial = null;
						}
					}
					if (criManaMovieMaterial != null)
					{
						int instanceID = criManaMovieMaterial.GetInstanceID();
						if (bindDict.ContainsKey(instanceID) && bindDict[instanceID] != guid)
						{
							component.SetGenericBinding(this, null);
						}
						else
						{
							if (bindDict.ContainsKey(instanceID))
							{
								try
								{
									bool flag = bindDict.Remove(instanceID);
								}
								catch (global::System.Exception ex)
								{
									if (!(ex is object))
									{
										throw ex;
									}
									global::CP.LogUtility.LogError("[CRIWARE] Timeline / Mana: (Internal) Binding dictionary logic error");
								}
							}
							RemoveTrackFromBindDict(this);
							try
							{
								bindDict.Add(instanceID, guid);
							}
							catch (global::System.Exception ex2)
							{
								if (!(ex2 is object))
								{
									throw ex2;
								}
								global::CP.LogUtility.LogError("[CRIWARE] Timeline / Mana: (Internal) Binding dictionary logic error");
							}
						}
					}
					else
					{
						RemoveTrackFromBindDict(this);
					}
					
				}
			}
			return scriptPlayable;
		}

		public void RequestSeekReset()
		{
			behaviour?.RequestSeekReset();
		}

		public void SetResolver(IManaResolver resolver)
		{
			Resolver = resolver;
			foreach (global::UnityEngine.Timeline.TimelineClip clip in GetClips())
			{
				UnityEngine.Object asset = clip.asset;
				SekaiManaClip sekaiManaClip = ((asset is null || !(asset is SekaiManaClip)) ? null : (asset as SekaiManaClip));
				if (!(sekaiManaClip == null))
				{
					sekaiManaClip.SetResolver(resolver);
				}
			}
		}

		public void UnbindMovieMaterial()
		{
			RemoveTrackFromBindDict(this);
			Resolver.AllReleaseMovieMaterials();
		}

		private void OnDestroy()
		{
			UnbindMovieMaterial();
		}

		public void SetUpManaMaterial()
		{
			SekaiManaMixerBehaviour sekaiManaMixerBehaviour = behaviour;
			if (sekaiManaMixerBehaviour == null)
			{
				return;
			}
			global::UnityEngine.Timeline.TimelineClip[] array = sekaiManaMixerBehaviour.m_clips;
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
			uint num3 = (uint)num;
			while (true)
			{
				if ((uint)num2 >= num3)
				{
					throw new global::System.IndexOutOfRangeException();
				}
				SekaiManaMixerBehaviour sekaiManaMixerBehaviour2 = behaviour;
				if (sekaiManaMixerBehaviour2 == null)
				{
					throw new global::System.NullReferenceException();
				}
				sekaiManaMixerBehaviour2.SetUpManaMaterial(array[(nint)num2]);
				int num4 = array.Length;
				if (num2 + 1L >= num4)
				{
					break;
				}
				num2++;
				num3 = (uint)num4;
			}
		}

		private static void RemoveTrackFromBindDict(SekaiManaTrack trackAsset)
		{
			if (bindDict.Count == 0)
			{
				return;
			}
			global::System.Collections.Generic.List<int> list = new global::System.Collections.Generic.List<int>();
			foreach (global::System.Collections.Generic.KeyValuePair<int, global::System.Guid> item in bindDict)
			{
				global::System.Guid guid = trackAsset.guid;
				if (item.Value == guid)
				{
					list.Add(item.Key);
				}
			}
			foreach (int item2 in list)
			{
				try
				{
					bool flag = bindDict.Remove(item2);
				}
				catch (global::System.Exception ex)
				{
					if (ex is object)
					{
						global::UnityEngine.Debug.LogError("[CRIWARE] Timeline / Mana: (Internal) Binding dictionary logic error");
						continue;
					}
					throw ex;
				}
			}
			list.Clear();
		}
	}
}
