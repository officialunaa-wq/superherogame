using UnrealBuildTool;

public class SuperheroGameTarget : TargetRules
{
	public SuperheroGameTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Game;
		DefaultBuildSettings = BuildSettingsVersion.Latest;
		IncludeOrderVersion = EngineIncludeOrderVersion.Latest;
		ExtraModuleNames.Add("SuperheroGame");
	}
}
