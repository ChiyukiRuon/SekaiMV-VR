using CP;
using CriWare;

namespace Sekai.LivePerformance
{
	public class SekaiAtomResolver : IAtomResolver
	{
		public enum AtomSourceType
		{
			Bgm,
			Se
		}

		private AtomSourceType _type;

		public SekaiAtomResolver(AtomSourceType type)
		{
			_type = type;
		}

		public float GetBaseVolume()
		{
			return _type switch
			{
				AtomSourceType.Bgm => global::CP.SingletonMonoBehaviour<global::Sekai.SoundManager>.Instance.BGMPlayer.PlayerVolume, 
				AtomSourceType.Se => global::CP.SingletonMonoBehaviour<global::Sekai.SoundManager>.Instance.SoundEffectPlayer.PlayerVolume, 
				_ => 1f, 
			};
		}

		public global::CriWare.CriAtomExAcb GetAcbForPreview(string fileName)
		{
			return null;
		}
	}
}
