using System.Collections.Generic;

namespace TurboDns;

public class GameProfileData
{
	public string Name { get; set; } = "";

	public List<GameEndpointData> Endpoints { get; set; } = new List<GameEndpointData>();
}
