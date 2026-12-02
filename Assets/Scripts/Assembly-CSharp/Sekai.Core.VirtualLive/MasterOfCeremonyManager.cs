using System;
using System.Collections.Generic;
using CP;
using DG.Tweening;
using Sekai.Core.Model;

using UnityEngine;

namespace Sekai.Core.VirtualLive
{
	public class MasterOfCeremonyManager
	{
		private static readonly int MaxCharacterCount = 6;

		

		private global::UnityEngine.Transform root;

		private int?[] spawnCharacterIds = new int?[MaxCharacterCount];

		

		

		

		

		public void Load()
		{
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

		

		

		

		

		

		

		public void StopAllVoices()
		{
			
			
			long num = 0L;
			while (true)
			{
				
				
				
				num++;
			}
		}

		

		

		

		

		

		

		

		

		

		
	}
}
