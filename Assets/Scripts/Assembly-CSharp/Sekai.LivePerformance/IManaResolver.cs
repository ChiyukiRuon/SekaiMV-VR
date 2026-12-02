using System.Collections.Generic;
using CriWare;

using UnityEngine;

namespace Sekai.LivePerformance
{
	public interface IManaResolver
	{
		

		void SetupMovieMaterial(global::System.Collections.Generic.List<global::Sekai.LivePerformance.ManaMeshInfo> targetMeshInfos, global::CriWare.CriManaMovieMaterial movieMaterial);

		void ReleaseMovieMaterial(global::System.Collections.Generic.List<global::Sekai.LivePerformance.ManaMeshInfo> targetMeshInfos);

		void AllReleaseMovieMaterials();

		global::System.Collections.Generic.List<global::Sekai.LivePerformance.ManaMeshInfo> CreateMeshInfos(SekaiManaClip.TargetMeshData[] targetMeshData);

		ManaMeshInfo CreateMeshInfo(string targetName, global::UnityEngine.Transform stage);

		global::UnityEngine.Transform GetStageParent();
	}
}
