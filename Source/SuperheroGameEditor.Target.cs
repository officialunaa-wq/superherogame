using UnrealBuildTool;

public class SuperheroGameEditorTarget : TargetRules
{
	public SuperheroGameEditorTarget(TargetInfo Target) : base(Target)
	{
		Type = TargetType.Editor;
		DefaultBuildSettings = BuildSettingsVersion.Latest;
		IncludeOrderVersion = EngineIncludeOrderVersion.Latest;
		ExtraModuleNames.Add("SuperheroGame");
	}
}
