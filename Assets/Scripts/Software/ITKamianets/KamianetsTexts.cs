using System.Collections.Generic;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Every text of this software in Ukrainian. The English text is the key.</summary>
	public static class KamianetsTexts
	{
		public static readonly IReadOnlyDictionary<string, string> Ukrainian = new Dictionary<string, string>
		{
			["IT Kamianets"] = "IT Кам’янець",
			["Employees, businesses and jobs"] = "Працівники, бізнеси, вакансії",
			["People of the city who look for work now."] = "Люди міста, які зараз шукають роботу.",
		};
	}
}
