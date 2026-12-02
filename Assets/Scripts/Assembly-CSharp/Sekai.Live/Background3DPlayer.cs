using System;
using System.Collections.Generic;
using System.Diagnostics;
using Sekai.Core;
using Sekai.Core.Live;
using Sekai.Extensions;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sekai.Live
{
	public class Background3DPlayer : global::UnityEngine.MonoBehaviour, global::Sekai.Core.Live.IMusicVideo3DPlayer
	{
		private global::Sekai.Core.MusicVideoData _currentMvData;

		private readonly global::System.Collections.Generic.Dictionary<string, global::UnityEngine.Object> _timelineBindingObject = new global::System.Collections.Generic.Dictionary<string, global::UnityEngine.Object>();

		private NodeBase[] _nodes = new NodeBase[0];

		private TimelineNode _timelineNode;

		private CameraNodeBase _cameraNode;

		private CharacterNode _characterNode;

		private StageNode _stageNode;

		private PenlightNode _penlightNode;

		private LightNode _lightNode;

		private double _maxTimelineDuration = -1.0;

		private bool _isCreateNodes;

		private bool _isNodesActive;

		public double TimelineDuration => _maxTimelineDuration;

		public void Setup(bool isCreateNode, global::Sekai.Core.MusicVideoData mvData)
		{
			_isCreateNodes = isCreateNode;
			if (isCreateNode)
			{
				_currentMvData = mvData;
				if (_currentMvData == null)
				{
					_isCreateNodes = false;
				}
				_timelineNode = new TimelineNode();
				_cameraNode = new CameraNode();
				_lightNode = new LightNode();
				_stageNode = new StageNode();
				_characterNode = new CharacterNode();
				_penlightNode = new PenlightNode();
				_nodes = new NodeBase[6] { _timelineNode, _cameraNode, _lightNode, _stageNode, _characterNode, _penlightNode };
				_nodes.ForEach((NodeBase n, int _) =>
				{
					n.Initialize(_timelineBindingObject, transform);
				});
				TimelineNode timelineNode = _timelineNode;
				if (timelineNode == null)
				{
					throw new global::System.NullReferenceException();
				}
				CreateEffectRoot(parent: transform, effectRoot: out timelineNode.EffectRoot);
			}
		}

		public void OnLoad(global::Sekai.Core.RuntimeMusicVideoData runtimeMvData, global::Sekai.Core.MusicVideoData parentMvData)
		{
			if (!_isCreateNodes)
			{
				return;
			}
			_nodes.ForEach((NodeBase n, int _) =>
			{
				global::Sekai.Core.RuntimeMusicVideoData runtimeMvData2 = runtimeMvData;
				Background3DPlayer background3DPlayer = this;
				n.OnLoad(runtimeMvData2, background3DPlayer._currentMvData, parentMvData);
			});
			global::UnityEngine.SkinnedMeshRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<global::UnityEngine.SkinnedMeshRenderer>();
			if (componentsInChildren.Length >= 1)
			{
				long num = 0L;
				int num2 = 0;
				while (true)
				{
					global::UnityEngine.SkinnedMeshRenderer skinnedMeshRenderer = componentsInChildren[(nint)num];
					if (skinnedMeshRenderer.sharedMesh != null)
					{
						skinnedMeshRenderer.shadowCastingMode = global::UnityEngine.Rendering.ShadowCastingMode.Off;
						skinnedMeshRenderer.receiveShadows = false;
						skinnedMeshRenderer.motionVectorGenerationMode = global::UnityEngine.MotionVectorGenerationMode.ForceNoMotion;
						skinnedMeshRenderer.skinnedMotionVectors = false;
						skinnedMeshRenderer.lightProbeUsage = global::UnityEngine.Rendering.LightProbeUsage.Off;
						skinnedMeshRenderer.reflectionProbeUsage = global::UnityEngine.Rendering.ReflectionProbeUsage.Off;
					}
					if (num2 + 1 >= componentsInChildren.Length)
					{
						break;
					}
					num = (uint)(num2 + 1);
					num2++;
				}
			}
			TimelineNode timelineNode = _timelineNode;
			_maxTimelineDuration = timelineNode.TimelineDuration;
			timelineNode.BindTimeline();
			if (runtimeMvData.isCutIn)
			{
				SetupCutIn();
			}
			else
			{
				SetupMain();
			}
		}

		private void SetupMain()
		{
			if (_isCreateNodes)
			{
				CharacterNode characterNode = _characterNode;
				if (characterNode == null)
				{
					SetNodeActive(active: true);
					return;
				}
				characterNode.OnUpdateCharacterState(global::Sekai.Core.CharacterModel.ModelState.Normal);
			}
			SetNodeActive(active: true);
		}

		private void SetupCutIn()
		{
			if (_isCreateNodes)
			{
				CharacterNode characterNode = _characterNode;
				if (characterNode == null)
				{
					SetNodeActive(active: false);
					return;
				}
				characterNode.OnUpdateCharacterState(global::Sekai.Core.CharacterModel.ModelState.Disable);
			}
			SetNodeActive(active: false);
		}

		private void CreateEffectRoot(out global::UnityEngine.Transform effectRoot, global::UnityEngine.Transform parent)
		{
			effectRoot = new global::UnityEngine.GameObject("Effect").transform;
			effectRoot.SetParent(parent, worldPositionStays: false);
		}

		public void SetNodeActive(bool active)
		{
			NodeBase[] nodes = _nodes;
			_isNodesActive = active;
			if (nodes.Length >= 1)
			{
				long num = 0L;
				int num2 = 0;
				while (true)
				{
					NodeBase nodeBase = nodes[(nint)num];
					if (!(nodeBase.NodeName == "Timeline"))
					{
						nodeBase.Transform.gameObject.SetActive(active);
					}
					if (num2 + 1 >= nodes.Length)
					{
						break;
					}
					num = (uint)(num2 + 1);
					num2++;
				}
			}
			TimelineNode timelineNode = _timelineNode;
			if (timelineNode != null && timelineNode.EffectRoot != null)
			{
				_timelineNode.OnSetNodeActive(active);
			}
		}

		public void OnOffScreenSimulateUpdate(bool offscreenSimulate)
		{
			if (_isCreateNodes)
			{
				_characterNode?.OnSuppressSpringBoneUpdate(offscreenSimulate);
			}
		}

		public void UpdateCharacterState(global::Sekai.Core.CharacterModel.ModelState state)
		{
			if (_isCreateNodes)
			{
				_characterNode?.OnUpdateCharacterState(state);
			}
		}

		public void Unload()
		{
			if (_currentMvData != null)
			{
				global::Sekai.Core.StageFactory.UnloadStage(_currentMvData);
				global::Sekai.Core.StageFactory.UnloadDecoration(_currentMvData.StageInfo.StageDecorationInfos);
				foreach (global::System.Collections.Generic.KeyValuePair<string, global::UnityEngine.Object> item in _timelineBindingObject)
				{
					UnityEngine.Object.Destroy(item.Value);
				}
				global::Sekai.Core.StageFactory.UnloadPenlight(_currentMvData.StageInfo.PenlightInfo);
				_currentMvData = null;
			}
			_nodes.ForEach((NodeBase n, int _) =>
			{
				n?.Unload();
			});
		}

		[global::System.Diagnostics.ConditionalAttribute("SEKAI_3D")]
		public void SetDebugShaderKeyword(bool enable)
		{
			if (enable)
			{
				global::UnityEngine.Shader.EnableKeyword("_DEBUG_SEKAI");
			}
			else
			{
				global::UnityEngine.Shader.DisableKeyword("_DEBUG_SEKAI");
			}
		}

		public void MusicStart(float time)
		{
			_nodes.ForEach((NodeBase n, int _) =>
			{
				n.OnReset();
			});
			_timelineNode?.OnMusicStart(time);
			_characterNode?.OnMusicStart();
		}

		public void Pause(float time)
		{
			_timelineNode?.OnPause(time);
			_characterNode?.OnPause();
		}

		public void Resume(float time)
		{
			_timelineNode?.OnResume(time);
			_characterNode?.OnResume();
		}

		public void Retry()
		{
			_timelineNode?.OnRetry();
		}

		public void OnUpdate(float time)
		{
			if (_isNodesActive)
			{
				_cameraNode?.OnUpdate();
			}
		}
	}
}
