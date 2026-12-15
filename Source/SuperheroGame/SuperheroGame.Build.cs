using UnrealBuildTool;

public class SuperheroGame : ModuleRules
{
	public SuperheroGame(ReadOnlyTargetRules Target) : base(Target)
	{
		PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;

		// Lets code include headers by folder, e.g. #include "Core/SuperheroGameMode.h"
		PublicIncludePaths.Add(ModuleDirectory);

		PublicDependencyModuleNames.AddRange(new string[]
		{
			"Core",
			"CoreUObject",
			"Engine",
			"InputCore",
			"EnhancedInput",

			// Gameplay Ability System (abilities, attributes, effects, tags)
			"GameplayAbilities",
			"GameplayTags",
			"GameplayTasks",

			// Chaos destruction (Geometry Collections, physics fields)
			"PhysicsCore",
			"Chaos",
			"GeometryCollectionEngine",
			"FieldSystemEngine"
		});
	}
}
