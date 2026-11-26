using System;

namespace TurboDns;

public record PingSample(DateTime TimeUtc, int LatencyMs);
