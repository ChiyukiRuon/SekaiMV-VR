using System;
using System.Collections.Generic;
using CP;
using CriWare;

using Sekai.Extensions;

using UnityEngine;
using UnityEngine.UI;

namespace Sekai.LivePerformance
{
	public class SekaiManaResolver : IManaResolver
	{
		

		private global::UnityEngine.Transform _stageParent;

		private readonly global::UnityEngine.GameObject[] _decorations;

		private ManaMeshInfoContainer infoContainer;

		private bool _isArchive;

		

		public void SetupMovieMaterial(global::System.Collections.Generic.List<global::Sekai.LivePerformance.ManaMeshInfo> targetMeshInfos, global::CriWare.CriManaMovieMaterial movieMaterial)
		{
			SetupMovieMaterial(targetMeshInfos, movieMaterial.material);
		}

		public void SetupMovieMaterial(global::System.Collections.Generic.List<global::Sekai.LivePerformance.ManaMeshInfo> targetMeshInfos, global::UnityEngine.Material material)
		{
			if (targetMeshInfos == null || targetMeshInfos.Count < 1)
			{
				return;
			}
			int num = 0;
			while (true)
			{
				SetupMaterial(targetMeshInfos[num], material);
				if (num + 1 >= targetMeshInfos.Count)
				{
					break;
				}
				num++;
			}
		}

		public void ReleaseMovieMaterial(global::System.Collections.Generic.List<global::Sekai.LivePerformance.ManaMeshInfo> targetMeshInfos)
		{
			if (targetMeshInfos == null || targetMeshInfos.Count < 1)
			{
				return;
			}
			int num = 0;
			while (true)
			{
				ReleaseMaterial(targetMeshInfos[num]);
				if (num + 1 >= targetMeshInfos.Count)
				{
					break;
				}
				num++;
			}
		}

		public void AllReleaseMovieMaterials()
		{
			foreach (ManaMeshInfo value in infoContainer.MeshInfoMap.Values)
			{
				ReleaseMaterial(value);
			}
		}

		

		private void SetupMaterial(ManaMeshInfo manaMeshInfo, global::UnityEngine.Material movieMaterial)
		{
			if (manaMeshInfo != null)
			{
				if (manaMeshInfo.Renderer != null)
				{
					manaMeshInfo.Renderer.material = movieMaterial;
				}
				else if (manaMeshInfo.Graphic != null)
				{
					manaMeshInfo.Graphic.material = movieMaterial;
				}
			}
		}

		private void ReleaseMaterial(ManaMeshInfo manaMeshInfo)
		{
			if (manaMeshInfo != null)
			{
				if (manaMeshInfo.Renderer != null)
				{
					manaMeshInfo.Renderer.material = manaMeshInfo.OriginalMaterial;
				}
				else if (manaMeshInfo.Graphic != null)
				{
					manaMeshInfo.Graphic.material = manaMeshInfo.OriginalMaterial;
				}
			}
		}

		public global::System.Collections.Generic.List<global::Sekai.LivePerformance.ManaMeshInfo> CreateMeshInfos(SekaiManaClip.TargetMeshData[] targetMeshData)
		{
			global::UnityEngine.Transform stageParent = _stageParent;
			global::System.Collections.Generic.List<global::Sekai.LivePerformance.ManaMeshInfo> list = new global::System.Collections.Generic.List<global::Sekai.LivePerformance.ManaMeshInfo>();
			if (!targetMeshData.IsNullOrEmpty())
			{
				if (targetMeshData.Length < 1)
				{
					return list;
				}
				long num = 0L;
				int num2 = 0;
				while (true)
				{
					SekaiManaClip.TargetMeshData targetMeshData2 = targetMeshData[(nint)num];
					string[] meshPaths = targetMeshData2.meshPaths;
					if (meshPaths.Length >= 1)
					{
						long num3 = 0L;
						while (true)
						{
							ManaMeshInfo manaMeshInfo = CreateMeshInfo(path: meshPaths[(nint)num3], meshType: targetMeshData2.meshType, decorationIndex: targetMeshData2.decorationIndex, stage: stageParent);
							if (manaMeshInfo != null)
							{
								list.Add(manaMeshInfo);
							}
							if (num3 + 1L >= meshPaths.Length)
							{
								break;
							}
							num3++;
						}
					}
					if (num2 + 1 >= targetMeshData.Length)
					{
						break;
					}
					num = (uint)(num2 + 1);
					num2++;
				}
				return list;
			}
			return list;
		}

		public ManaMeshInfo CreateMeshInfo(string targetName, global::UnityEngine.Transform stage)
		{
			global::UnityEngine.Transform transform = stage.Find(targetName);
			ManaMeshInfo manaMeshInfo;
			if (transform == null)
			{
				global::UnityEngine.Debug.LogWarning("[Sekai Mana Clip] Target Mesh Names に不正なメッシュ名が含まれています => " + targetName);
				manaMeshInfo = null;
			}
			else
			{
				global::UnityEngine.Renderer component = transform.GetComponent<global::UnityEngine.Renderer>();
				global::UnityEngine.UI.Graphic component2 = transform.GetComponent<global::UnityEngine.UI.Graphic>();
				manaMeshInfo = new ManaMeshInfo(component.sharedMaterial);
				manaMeshInfo.Renderer = component;
				manaMeshInfo.Graphic = component2;
			}
			return manaMeshInfo;
		}

		private ManaMeshInfo CreateMeshInfo(SekaiManaClip.TargetMeshData.MeshType meshType, int decorationIndex, string path, global::UnityEngine.Transform stage)
		{
			string text;
			string targetMeshName;
			switch (meshType)
			{
			case SekaiManaClip.TargetMeshData.MeshType.Base:
				
				break; break;
			default:
				return infoContainer.GetMeshInfo("", stage);
			case SekaiManaClip.TargetMeshData.MeshType.Decoration:
				{
					if ((uint)decorationIndex >> 31 << 31 != 0)
					{
						break;
					}
					global::UnityEngine.GameObject[] decorations = _decorations;
					if (decorations.Length <= decorationIndex)
					{
						break;
					}
					global::UnityEngine.GameObject gameObject = decorations[decorationIndex];
					text = gameObject.name;
					if (!_isArchive)
					{
						if (gameObject.gameObject.activeSelf)
						{
							
						}
						text = $"StageDecoration{GetCurrentActiveDecorationIndex(stage)}";
					}
					targetMeshName = text + "/" + path;
					return infoContainer.GetMeshInfo(targetMeshName, stage);
				}
				
				return infoContainer.GetMeshInfo(targetMeshName, stage);
			}
			global::CP.LogUtility.LogError((global::CP.LogFilterType)0, $"Invalid decoration index: {decorationIndex} for path: {path}");
			return null;
		}

		public global::UnityEngine.Transform GetStageParent()
		{
			return _stageParent;
		}

		private int GetCurrentActiveDecorationIndex(global::UnityEngine.Transform stage)
		{
			if (stage.childCount >= 1)
			{
				int num = 0;
				while (true)
				{
					global::UnityEngine.Transform child = stage.GetChild(num);
					if (child.gameObject.activeSelf && child.name.StartsWith("StageDecoration"))
					{
						return int.Parse(child.name.Substring("StageDecoration".Length));
					}
					if (num + 1 >= stage.childCount)
					{
						break;
					}
					num++;
				}
				return 0;
			}
			return 0;
		}
	}
}
