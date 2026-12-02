using System;
using System.Collections.Generic;
using Beebyte.Obfuscator;
using CP;
using Sekai.Constants;
using Sekai.UI;
using Sekai.Utility;
using UnityEngine;

namespace Sekai
{
	public class ChangeLiveCostumeColorCell : global::Sekai.UI.ListViewItem
	{
		public class ViewData
		{
			public MasterCostume3DDataModel MasterData { get; set; }

			public UserCostume3DStatus UserData { get; set; }

			public bool IsSelected { get; set; }

			public bool IsLocked { get; set; }
		}

		[global::UnityEngine.SerializeField]
		private global::Sekai.UI.CustomToggle radioButton;

		[global::UnityEngine.SerializeField]
		private global::UnityEngine.RectTransform thumbnailRoot;

		[global::UnityEngine.SerializeField]
		private global::Sekai.UI.CustomText colorNameText;

		[global::UnityEngine.SerializeField]
		private global::UnityEngine.GameObject lockObject;

		[global::UnityEngine.SerializeField]
		private global::Sekai.UI.CustomText balloonText;

		[global::UnityEngine.SerializeField]
		private global::Sekai.UI.CustomImage balloonBack;

		[global::UnityEngine.SerializeField]
		private global::UnityEngine.GameObject selectedObject;

		[global::UnityEngine.SerializeField]
		private global::Sekai.UI.CustomButton button;

		private ViewData viewData;

		private int pageSize = 1;

		private int currentPageIndex;

		private int onePagesize = 9;

		private float iconWidth = 94f;

		private int characterInstanceSize;

		private global::System.Collections.Generic.List<global::Sekai.UIPartsCharacterIcon> characterIcons;

		[global::UnityEngine.SerializeField]
		private global::UnityEngine.GameObject unreleaseObject;

		public ViewData Data
		{
			get
			{
				return viewData;
			}
			set
			{
				viewData = value;
			}
		}

		public global::System.Action<global::Sekai.ChangeLiveCostumeColorCell> OnClick { get; set; }

		public bool IsOn
		{
			get
			{
				return radioButton.isOn;
			}
			set
			{
				radioButton.isOn = value;
			}
		}

		public bool IsSelected
		{
			get
			{
				return selectedObject.activeSelf;
			}
			set
			{
				selectedObject.SetActive(value);
			}
		}

		public bool IsUnrelease
		{
			get
			{
				return unreleaseObject.activeSelf;
			}
			set
			{
				unreleaseObject.SetActive(value);
			}
		}

		public void Setup(ViewData viewData, UnitType selectUnitType, ScreenLayerLiveCostumeSelect.SelectMode mode)
		{
			this.viewData = viewData;
			UserCostume3DStatus userData = viewData.UserData;
			if (userData != null)
			{
				CostumeStatus status = userData.Status;
				if (mode == ScreenLayerLiveCostumeSelect.SelectMode.TryOn || status == CostumeStatus.available)
				{
					goto IL_0093;
				}
			}
			else if (mode == ScreenLayerLiveCostumeSelect.SelectMode.TryOn)
			{
				goto IL_0093;
			}
			lockObject.SetActive(value: true);
			balloonText.text = CostumeUtility.GetReleaseConditionText(viewData.MasterData, viewData.UserData);
			float preferredWidth = balloonText.preferredWidth;
			global::UnityEngine.RectTransform rectTransform = balloonBack.rectTransform;
			global::UnityEngine.Vector2 sizeDelta = balloonBack.rectTransform.sizeDelta;
			global::UnityEngine.Vector2 sizeDelta2 = default;
			float x;
			if (!(preferredWidth + 40f < 510f))
			{
				float num = preferredWidth + 40f;
				float num2 = 950f;
				float num3 = num;
				uint num4 = (uint)global::System.BitConverter.SingleToInt32Bits(num3);
				uint num5 = (uint)global::System.BitConverter.SingleToInt32Bits(num2);
				x = ((num3 == num2) ? global::System.BitConverter.Int32BitsToSingle((int)(num4 | num5)) : (((num4 & 0x7FFFFFFF) > 2139095040 && (num4 & 0x400000) == 0) ? global::System.BitConverter.Int32BitsToSingle((int)(num4 | 0x400000)) : (((num5 & 0x7FFFFFFF) > 2139095040 && (num5 & 0x400000) == 0) ? global::System.BitConverter.Int32BitsToSingle((int)(num5 | 0x400000)) : (((num4 & 0x7FFFFFFF) > 2139095040) ? global::System.BitConverter.Int32BitsToSingle((int)(num4 | 0x400000)) : (((num5 & 0x7FFFFFFF) > 2139095040) ? global::System.BitConverter.Int32BitsToSingle((int)(num5 | 0x400000)) : ((!(num3 < num2)) ? num2 : num3))))));
			}
			else
			{
				x = 510f;
			}
			sizeDelta2.x = x;
			sizeDelta2.y = sizeDelta.y;
			rectTransform.sizeDelta = sizeDelta2;
			this.viewData.IsLocked = true;
			unreleaseObject.SetActive(value: false);
			IL_0394:
			selectedObject.SetActive(viewData.IsSelected);
			UserResource resource = new UserResource(viewData.MasterData.Id, global::Sekai.Constants.ResourceType.costume_3d, 1, 1);
			UnitType? unitType = null;
			unitType = selectUnitType;
			UIPartsThumbnail uIPartsThumbnail = global::Sekai.Utility.ResourceBoxUtility.CreateThumbnail(resource, thumbnailRoot, UIPartsThumbnail.Size.L, new UserResourceFactory.ResourceSetting.Setting
			{
				CostumeModelUnit = unitType
			});
			MasterCostume3DDataModel masterData = viewData.MasterData;
			colorNameText.text = masterData.ColorName;
			return;
			IL_0093:
			lockObject.SetActive(value: false);
			button.enabled = true;
			CostumeStatus status2 = viewData.UserData.Status;
			unreleaseObject.SetActive(status2 != CostumeStatus.available);
			this.viewData.IsLocked = false;
			goto IL_0394;
		}

		[global::Beebyte.Obfuscator.SkipAttribute]
		public void OnClickInnerCell()
		{
			ViewData viewData = this.viewData;
			if (viewData.IsLocked)
			{
				bool flag = string.IsNullOrEmpty(viewData.MasterData.HowToObtain);
				ViewData viewData2 = this.viewData;
				MasterCostume3DDataModel masterData = viewData2.MasterData;
				string messageBodyText = ((!flag) ? masterData.HowToObtain : CostumeUtility.GetReleaseConditionText(masterData, viewData2.UserData));
				ScreenManager instance = ScreenManager.Instance;
				string empty = string.Empty;
				instance.Show1ButtonDialog<Common1ButtonDialog>(DialogType.Common1ButtonDialog, "WORD_RELEASE_CONDITION", empty, empty, null).SetMessageBodyText(messageBodyText);
			}
			global::CP.SystemUtility.SafeCallback(OnClick, this);
		}
	}
}
