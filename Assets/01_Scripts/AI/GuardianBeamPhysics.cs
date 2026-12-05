using UnityEngine;

namespace Fracture.AI
{
    public static class GuardianBeamPhysics
    {
        /// <summary>La máscara de visión bloquea primero; solo el primer jugador alcanzado recibe el pulso.
        /// Collider.Raycast permite consultar las cápsulas aunque Player se excluya de la máscara de visión.</summary>
        public static int FirstPlayer(GuardianBeamSnapshot pulse, float range, LayerMask mask, Collider[] players)
        {
            var ray = new Ray(pulse.Origin, pulse.Direction);
            float nearest = UnityEngine.Physics.Raycast(ray, out var cover, range, mask, QueryTriggerInteraction.Ignore)
                ? cover.distance : range;
            int result = cover.collider ? System.Array.IndexOf(players, cover.collider) : -1;
            for (int i = 0; i < players.Length; ++i)
            {
                var player = players[i];
                if (player && player.enabled && player.gameObject.activeInHierarchy
                    && player.Raycast(ray, out var hit, range)
                    && (hit.distance < nearest || (!cover.collider && result < 0 && hit.distance <= nearest)))
                { nearest = hit.distance; result = i; }
            }
            return result;
        }
    }
}
