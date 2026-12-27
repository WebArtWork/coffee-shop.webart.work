using ITKamianets.Engine.Save;

namespace WebArtWork.CoffeeShop
{
	/// <summary>The one save slot of the game, through 3d-unity-save, with the previous good save kept as a backup.</summary>
	public sealed class BusinessSave
	{
		public const string GameId = "coffee-shop";
		const string Slot = "business";
		const int PayloadVersion = 1;

		readonly SaveStore _store;

		/// <param name="directory">Where the save goes; the persistent data path when null (tests pass their own).</param>
		public BusinessSave(string directory = null)
		{
			_store = new SaveStore(GameId, directory, true);
		}

		/// <summary>False when the newest save must not be overwritten (it comes from a newer version of the game).</summary>
		public bool CanWrite { get; private set; } = true;

		public BusinessState LoadOrNew()
		{
			var result = _store.Load<BusinessState>(Slot, PayloadVersion);
			if (result.Ok) return result.Value;
			if (result.Status == SaveStatus.NotFound) return new BusinessState();
			if (result.Status == SaveStatus.Corrupt)
			{
				var backup = _store.LoadBackup<BusinessState>(Slot, PayloadVersion);
				return backup.Ok ? backup.Value : new BusinessState();
			}
			CanWrite = false;
			return new BusinessState();
		}

		public bool Write(BusinessState state) => CanWrite && _store.Save(Slot, state, PayloadVersion) == SaveStatus.Ok;

		public void Delete() => _store.Delete(Slot);
	}
}
