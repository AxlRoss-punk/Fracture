using Fusion;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Entrada que cada cliente envía al host por tick (F3-04/F3-05). Solo intención: el host decide
    /// movimiento, origen del rayo y resultado de las habilidades.
    /// </summary>
    public struct NetPlayerInput : INetworkInput
    {
        public const int ButtonJump = 0;
        public const int ButtonSprint = 1;
        public const int ButtonFire = 2;     // usar la habilidad seleccionada (flanco)
        public const int ButtonInteract = 4; // mantener E: activar estabilizador
        public const int ButtonRetry = 5;    // mantener R: checkpoint (1,5 s) / reiniciar (4 s)
        public const int ButtonGravity = 3;  // habilidad seleccionada: activa = Gravedad, inactiva = Empuje
        public const int ButtonMagnetism = 6;
        public const int ButtonMagneticNegative = 7;
        public const int ButtonMagneticRemove = 8;
        public const int ButtonMagneticReset = 9;
        public const int ButtonWind = 10;
        public const int ButtonGrenadePrepare = 11, ButtonGrenadeThrow = 12, ButtonGrenadeGravity = 13;
        // Signo de la carga N2 de la granada: viaja aunque Magnetismo no esté seleccionado (igual que Offline).
        public const int ButtonGrenadeNegative = 14;
        public const int ButtonShield = 15;
        public ulong ShieldSample;
        public ulong GrenadeInventoryRevision;

        public Vector2 Move;      // x derecha, y adelante; magnitud <= 1
        public float Yaw;         // grados, absoluto
        public float Pitch;       // grados; el host lo acota
        public NetworkButtons Buttons;
        public NetworkBool Capturing;
        public ulong EquipmentSequence;
        public NetworkBool ToggleWeapon;
        // F3-08d: eco de la vida observada; una muestra en vuelo no actúa después de una recolocación.
        public int LifeGeneration;
        public ulong CampaignEpoch;
        public ulong CampaignOperation;
        public LevelId CampaignLevel;
        public NetworkBool CampaignReady;
        // Eco del perfil/ámbito observado; no sustituir con los valores actuales al procesar el paquete.
        public ulong FeatureSignature;
        public ulong RunId;
        public ulong WorldEpoch;
        public ulong ActionTargetId;
        public ulong ActionTargetGeneration;
        // Eco de la foto observada. E solicita esta pieza; el host vuelve a consultar su propio rayo.
        public ulong DeviceEpoch;
        public ulong DevicePieceId;
        // Canal de selección para adaptadores nuevos. None conserva los botones históricos 1..5.
        public AbilityKind AdditionalAbility;
        public DevicePickupIntent DevicePickup => new DevicePickupIntent(DevicePieceId, DeviceEpoch);
        public bool MatchesLife(int generation) => LifeGeneration == generation;
        public bool MatchesContext(int generation, ulong epoch) => MatchesLife(generation) && CampaignEpoch == epoch;

        /// <summary>Selección exclusiva. Los botones secundarios magnéticos requieren magnetismo.</summary>
        public bool TrySelection(out AbilityKind kind)
        {
            bool gravity = Buttons.IsSet(ButtonGravity), magnetic = Buttons.IsSet(ButtonMagnetism), wind = Buttons.IsSet(ButtonWind);
            kind = AbilityKind.None;
            if (AdditionalAbility != AbilityKind.None)
            {
                if (gravity || magnetic || wind || Buttons.IsSet(ButtonMagneticNegative)
                    || Buttons.IsSet(ButtonMagneticRemove) || Buttons.IsSet(ButtonMagneticReset)) return false;
                kind = AdditionalAbility; return true;
            }
            if ((gravity ? 1 : 0) + (magnetic ? 1 : 0) + (wind ? 1 : 0) > 1) return false;
            if (!magnetic && (Buttons.IsSet(ButtonMagneticNegative) || Buttons.IsSet(ButtonMagneticRemove)
                || Buttons.IsSet(ButtonMagneticReset))) return false;
            kind = wind ? AbilityKind.Wind : magnetic ? AbilityKind.Magnetism : gravity ? AbilityKind.Gravity : AbilityKind.Push;
            return true;
        }
    }
}
