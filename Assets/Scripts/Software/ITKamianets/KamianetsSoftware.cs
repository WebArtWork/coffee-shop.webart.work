using System.Collections.Generic;

namespace WebArtWork.CoffeeShop
{
	/// <summary>IT Kamianets (https://itkamianets.com): people who look for work, businesses and jobs of the city.</summary>
	public sealed class KamianetsSoftware : HiringSoftware
	{
		public override string Id => "it-kamianets";
		public override string Name => "IT Kamianets";
		public override string Kind => "Employees, businesses and jobs";
		public override string About => "People of the city who look for work now.";
		public override string Site => "https://itkamianets.com";
		public override IReadOnlyDictionary<string, string> Ukrainian => KamianetsTexts.Ukrainian;
	}
}
