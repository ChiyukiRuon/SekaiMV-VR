using System.Collections.Generic;
using System.Linq;
using Sekai.Core.VirtualLive;

namespace Sekai
{
	public class MCData : BaseVirtualLiveData
	{
		public global::Sekai.Core.VirtualLive.MasterOfCeremonyData MasterOfCeremonyData { get; private set; }

		public MCData(MasterVirtualLiveSetlist setlist)
		{
			Setlist = setlist;
		}

		public override void Setup()
		{
			
			MasterOfCeremonyData = AssetBundleUtility.LoadAsset<global::Sekai.Core.VirtualLive.MasterOfCeremonyData>(AssetBundleNames.GetVirtualLivePerformerScenarioBundleName(Setlist.assetbundleName), Setlist.assetbundleName, disposeAssetBundle: true);
			if (MasterOfCeremonyData == null)
			{
				LogError("MCDataが存在しない(name=" + Setlist.assetbundleName + ")");
				return;
			}
			
			MusicVocals = new global::System.Collections.Generic.List<global::Sekai.MasterMusicVocal>();
		}

		public override global::System.Collections.Generic.List<string> GetDownloadAssetBundleNameList()
		{
			global::System.Collections.Generic.HashSet<string> hashSet = new global::System.Collections.Generic.HashSet<string>();
			if (!(MasterOfCeremonyData == null))
			{
				bool flag = hashSet.Add(AssetBundleNames.GetVirtualLivePerformerSeBundleName("mc_common"));
				string id = MasterOfCeremonyData.Id;
				bool flag2 = hashSet.Add(AssetBundleNames.GetVirtualLivePerformerVoiceBundleName((id != null) ? id : ""));
				
				
				
				
				
				
				
				
				
			}
			return hashSet.ToList();
		}
	}
}
