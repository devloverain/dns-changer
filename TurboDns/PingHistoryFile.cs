using System.Collections.Generic;

namespace TurboDns;

public class PingHistoryFile
{
	public Dictionary<string, List<PingSample>>? Servers { get; set; }
}
