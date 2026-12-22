using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared.Projectiles;

/// <summary>Visual response to a standard bullet, independent of ricochet eligibility.</summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CMUWallImpactComponent : Component
{
    [DataField(required: true)]
    public EntProtoId Effect;
}
