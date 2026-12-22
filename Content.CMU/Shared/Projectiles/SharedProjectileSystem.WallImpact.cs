using System.Numerics;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Collision.Shapes;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Dynamics;

namespace Content.Shared.Projectiles;

public abstract partial class SharedProjectileSystem
{
    private ImpactEffectEvent? CMUWallImpact(Entity<ProjectileComponent, PhysicsComponent> projectile,
        EntityUid target, Fixture? surface, Vector2? bounceNormal = null)
    {
        var (uid, bullet, body) = projectile;
        if (bullet.ImpactEffect?.Id != "BulletImpactEffect" ||
            !TryComp<CMUWallImpactComponent>(target, out var material))
            return null;

        // Predicted hits can arrive without a fixture.
        if (surface == null && TryComp<FixturesComponent>(target, out var fixtures))
        {
            foreach (var fixture in fixtures.Fixtures.Values)
            {
                if (!fixture.Hard)
                    continue;
                surface = fixture;
                break;
            }
        }

        var (center, facing) = _transform.GetWorldPositionRotation(target);
        var point = (-facing).RotateVec(_transform.GetWorldPosition(uid) - center);
        var velocity = (-facing).RotateVec(_physics.GetMapLinearVelocity(uid, body));
        var normal = bounceNormal ?? -velocity;
        if (surface?.Shape is PolygonShape wall)
        {
            // Projectile sensors have no contact manifold. Snap to the closest incoming
            // edge, keeping the hit on the segment even for grazing corner contacts.
            var closest = float.PositiveInfinity;
            var origin = point;
            for (var i = 0; i < wall.VertexCount; i++)
            {
                var n = wall.Normals[i];
                if (bounceNormal is { } reflected ? reflected != n : Vector2.Dot(n, velocity) >= 0)
                    continue;

                var start = wall.Vertices[i];
                var edge = wall.Vertices[(i + 1) % wall.VertexCount] - start;
                var t = Vector2.Dot(origin - start, edge) / edge.LengthSquared();
                var contact = start + edge * Math.Clamp(t, 0f, 1f);
                var distance = Vector2.DistanceSquared(origin, contact);
                if (distance >= closest)
                    continue;

                closest = distance;
                point = contact;
                normal = n;
            }
        }

        // Keep the effect on the grid even if this shot destroys the wall.
        var coords = _transform.GetMoverCoordinates(new EntityCoordinates(target, point));
        var parentRotation = _transform.GetWorldPositionRotation(coords.EntityId).WorldRotation;
        var rotation = (-normal).ToAngle() + facing - parentRotation;
        return new ImpactEffectEvent(material.Effect, GetNetCoordinates(coords))
        {
            CMURotation = unchecked((byte) Math.Round(rotation.Theta * 256 / Math.Tau)),
        };
    }
}
