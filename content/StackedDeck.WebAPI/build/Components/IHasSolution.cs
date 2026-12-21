using Fallout.Common;
using Fallout.Solutions;

namespace Components;

internal interface IHasSolution : IFalloutBuild
{
    [Solution(GenerateProjects = true)]
    Solution Solution => TryGetValue(() => Solution);
}
