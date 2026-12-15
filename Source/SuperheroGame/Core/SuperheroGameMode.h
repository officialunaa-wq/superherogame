#pragma once

#include "CoreMinimal.h"
#include "GameFramework/GameModeBase.h"
#include "SuperheroGameMode.generated.h"

/**
 * Base game mode for the project. Make a Blueprint child (BP_SuperheroGameMode)
 * and set its Default Pawn Class in the editor; no gameplay logic here yet (M0).
 */
UCLASS(Abstract)
class SUPERHEROGAME_API ASuperheroGameMode : public AGameModeBase
{
	GENERATED_BODY()

public:
	ASuperheroGameMode();
};
