using System.Collections.Generic;
using System.Linq;

using Sekai.Utility;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace Sekai.LivePerformance
{
	[global::UnityEngine.Timeline.TrackColorAttribute(0.8f, 0.6f, 0f)]
	[global::UnityEngine.Timeline.TrackBindingTypeAttribute(typeof(global::UnityEngine.Transform))]
	[global::UnityEngine.Timeline.TrackClipTypeAttribute(typeof(CharacterConstraintClip))]
	public class CharacterConstraintTrack : global::UnityEngine.Timeline.TrackAsset
	{
		private const int DISABLE_CHARACTER_ID = -1;

		private const string CharacterRootNodeObjectPath = "EntryPoint/Character";

		[global::UnityEngine.SerializeField]
		private int _characterId = -1;

		private int _prevCharacterId = -1;

		private global::UnityEngine.Playables.PlayableDirector _playableDirector;

		private global::UnityEngine.Transform _characterRoot;

		private global::UnityEngine.Transform _characterTransform;

		public int CharacterId => _characterId;

		public global::UnityEngine.Transform CharacterTransform => _characterTransform;

		public override global::UnityEngine.Playables.Playable CreateTrackMixer(global::UnityEngine.Playables.PlayableGraph graph, global::UnityEngine.GameObject go, int inputCount)
		{
			global::UnityEngine.Debug.Log("CharacterConstraintTrack: CreateTrackMixer");
			global::UnityEngine.Playables.Playable playable = base.CreateTrackMixer(graph, go, inputCount);
			global::UnityEngine.Playables.ScriptPlayable<global::Sekai.LivePerformance.CharacterConstraintMixerBehaviour> scriptPlayable = global::UnityEngine.Playables.ScriptPlayable<global::Sekai.LivePerformance.CharacterConstraintMixerBehaviour>.Create(graph, inputCount);
			_playableDirector = go.GetComponent<global::UnityEngine.Playables.PlayableDirector>();
			if (_playableDirector == null)
			{
				global::UnityEngine.Debug.LogError("CharacterConstraintTrack: _playableDirector == null");
			}
			else
			{
				global::System.Collections.Generic.IEnumerable<global::UnityEngine.Timeline.TimelineClip> enumerable = GetClips();
				if (enumerable != null)
				{
					CharacterConstraintMixerBehaviour behaviour = scriptPlayable.GetBehaviour();
					behaviour.SetCharacterConstraintTrack(this);
					behaviour.SetClips(enumerable.ToArray());
					if (UpdateCharacterBinding())
					{
						global::UnityEngine.Debug.Log("CharacterConstraintTrack: finished");
					}
				}
				else
				{
					global::UnityEngine.Debug.LogError("CharacterConstraintTrack: clips == null");
				}
			}
			return scriptPlayable;
		}

		public bool UpdateCharacterBinding()
		{
			if (_characterRoot == null)
			{
				_characterRoot = GetCharacterRoot();
			}
			if (!(_characterRoot == null))
			{
				if (_playableDirector == null)
				{
					global::UnityEngine.Debug.LogError("[CharacterConstraintTrack]: playableDirector == null");
					return false;
				}
				_characterTransform = FindCharacter(_characterId);
				bool flag = _characterTransform == null;
				global::UnityEngine.Playables.PlayableDirector playableDirector = _playableDirector;
				if (flag)
				{
					playableDirector.SetGenericBinding(this, null);
					return false;
				}
				playableDirector.SetGenericBinding(this, _characterTransform.gameObject);
				return true;
			}
			return false;
		}

		private void InActivePlayerParentConstraint()
		{
			if (!(_characterTransform == null))
			{
				global::Sekai.Utility.ConstraintUtility.RemoveParentConstraint(_characterTransform);
				_characterTransform.localPosition = global::UnityEngine.Vector3.zero;
				_characterTransform.localRotation = global::UnityEngine.Quaternion.identity;
			}
		}

		private global::UnityEngine.Transform GetCharacterRoot()
		{
			
			
			return null;
		}

		private global::UnityEngine.Transform FindCharacter(int characterId)
		{
			string text = $"Character{characterId}";
			global::UnityEngine.Transform characterRoot = _characterRoot;
			int num = 0;
			global::UnityEngine.Transform transform;
			while (true)
			{
				if (num < characterRoot.childCount)
				{
					transform = _characterRoot.GetChild(num);
					global::UnityEngine.GameObject gameObject = transform.gameObject;
					if (gameObject.activeSelf && gameObject.name == text)
					{
						break;
					}
					characterRoot = _characterRoot;
					num++;
					continue;
				}
				transform = null;
				break;
			}
			return transform;
		}
	}
}
