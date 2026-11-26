using System.Collections.Generic;

namespace TurboDns.Models;

public class DnsProvider
{
	public string Name { get; set; } = string.Empty;

	public List<string> Servers { get; set; } = new List<string>();

	public bool IsPinned { get; set; }
}
