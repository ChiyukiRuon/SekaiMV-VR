using System;
using System.Collections.Generic;
using System.Linq;
using CP;


namespace Sekai
{
	public class LiveEventData
	{
		internal enum VoiceSortValue
		{
			UnPlayedIsBonds,
			UnPlayedIsSpecial,
			Other
		}

		public SkillData[] Skills { get; private set; } = new SkillData[0];

		public CutinData[] Cutins { get; private set; } = new CutinData[0];

		public LiveEventData()
		{
		}

		

		

		

		

		

		private void SortCutInDataMulti(global::System.Collections.Generic.List<global::Sekai.CutinData> multiCutIns)
		{
			UserLiveCharacterArchiveVoiceModel userLiveCharacterArchiveVoices = new UserLiveCharacterArchiveVoiceModel();
			Cutins = multiCutIns.OrderBy((CutinData x) => x.Id).ThenBy((CutinData x) =>
			{
				return this.GetVoiceSortValue(x, userLiveCharacterArchiveVoices);
			}).ThenByDescending((CutinData x) => x.Master.Priority)
				.ThenBy((CutinData x) => global::System.Guid.NewGuid())
				.ToArray();
		}

		private VoiceSortValue GetVoiceSortValue(CutinData cutIn, UserLiveCharacterArchiveVoiceModel userLiveCharacterArchiveVoices)
		{
			MasterInGameCutInCharactersModel master = cutIn.Master;
			MasterInGameCutInCharactersModel.InGameCutInCharacterType cutInType = master.CutInType;
			switch (cutInType)
			{
			case MasterInGameCutInCharactersModel.InGameCutInCharacterType.bonds:
				return userLiveCharacterArchiveVoices.IsAlreadyReadPairCutIn(new MasterInGameCutInCharactersModel(master.Id)) ? VoiceSortValue.Other : VoiceSortValue.UnPlayedIsBonds;
			default:
				global::CP.LogUtility.LogError($"掛け合いボイスの種別が不正です > GetVoiceSortValue : {cutInType}");
				return VoiceSortValue.Other;
			case MasterInGameCutInCharactersModel.InGameCutInCharacterType.sp:
				return (!userLiveCharacterArchiveVoices.IsAlreadyReadPairCutIn(new MasterInGameCutInCharactersModel(master.Id))) ? VoiceSortValue.UnPlayedIsSpecial : VoiceSortValue.Other;
			case MasterInGameCutInCharactersModel.InGameCutInCharacterType.normal:
				return VoiceSortValue.Other;
			}
		}
	}
}
