using Fracture.Contracts;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fracture.AI
{
    /// <summary>Apoyo aparente de la esfera. Solo renderiza: no añade fuerzas, colliders ni luces reales.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(210)]
    public sealed class SentinelHoverBeamView : MonoBehaviour
    {
        [SerializeField] private SentinelStatePresenter _presenter;
        [SerializeField, Tooltip("Punto visual en la base de Visual_Centinela; nunca el pivote a ras del suelo.")]
        private Transform _sphereBase;
        [SerializeField] private LineRenderer _beam;
        [SerializeField] private LineRenderer _disc;
        [SerializeField, Tooltip("Material transparente compartido que respete el color/alfa de vértices.")]
        private Material _material;
        [SerializeField, Tooltip("Solo entorno firme. Excluir Manipulable, Jugador, Centinela y CuerpoNeutralizado.")]
        private LayerMask _groundMask = 1;
        [SerializeField, Min(.01f)] private float _maximumGroundDistance = 1.3f;
        [SerializeField, Range(2, 3)] private int _sampleEveryFrames = 3;
        [SerializeField, Min(.01f)] private float _baseWidth = .14f;
        [SerializeField, Min(.01f)] private float _groundWidth = .48f;
        [SerializeField, Min(.01f)] private float _discRadius = .24f;
        [SerializeField] private Color _color = new Color(.2f, .8f, 1f, .1f);
        private const int DiscSegments = 24;
        private int _nextSampleFrame;
        private bool _hasGround;
        private Vector3 _groundPoint, _groundNormal;

        private void OnEnable()
        {
            if (!_presenter) _presenter = GetComponentInParent<SentinelStatePresenter>();
            Configure(_beam); Configure(_disc);
            if (_beam)
            {
                _beam.loop = false; _beam.positionCount = 2;
                _beam.alignment = LineAlignment.View;
                _beam.startWidth = _baseWidth; _beam.endWidth = _groundWidth;
                _beam.startColor = _color;
                _beam.endColor = new Color(_color.r, _color.g, _color.b, _color.a * .3f);
            }
            if (_disc)
            {
                _disc.loop = true; _disc.positionCount = DiscSegments;
                _disc.alignment = LineAlignment.TransformZ;
                // Banda de radio mitad y anchura igual al radio: cubre hasta el centro como un disco.
                _disc.startWidth = _disc.endWidth = _discRadius;
                _disc.startColor = _disc.endColor = _color;
            }
            _hasGround = false; _nextSampleFrame = Time.frameCount;
            SetVisible(false);
        }

        private void Configure(LineRenderer line)
        {
            if (!line) return;
            line.enabled = false;
            line.useWorldSpace = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.lightProbeUsage = LightProbeUsage.Off;
            line.reflectionProbeUsage = ReflectionProbeUsage.Off;
            line.generateLightingData = false;
            if (_material) line.sharedMaterial = _material;
        }

        private void LateUpdate()
        {
            if (!_presenter || !_sphereBase || !_beam || !_disc || !_material
                || _presenter.Kind != SentinelKind.Sentinel || _presenter.State == SentinelState.Neutralized)
            {
                _hasGround = false; _nextSampleFrame = Time.frameCount;
                SetVisible(false); return;
            }
            Vector3 origin = _sphereBase.position;
            if (Time.frameCount >= _nextSampleFrame)
            {
                _nextSampleFrame = Time.frameCount + Mathf.Clamp(_sampleEveryFrames, 2, 3);
                _hasGround = UnityEngine.Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                    _maximumGroundDistance, _groundMask, QueryTriggerInteraction.Ignore);
                // Defensa adicional si un collider propio o un cuerpo móvil fue puesto por error en la máscara.
                if (_hasGround && (hit.transform.IsChildOf(_presenter.transform) || hit.rigidbody)) _hasGround = false;
                if (_hasGround) { _groundPoint = hit.point; _groundNormal = hit.normal; }
            }
            Vector3 delta = origin - _groundPoint;
            float horizontalSquared = delta.x * delta.x + delta.z * delta.z;
            bool visible = SentinelHoverBeamRules.IsVisible(_presenter.Kind, _presenter.State,
                _hasGround, delta.y, _maximumGroundDistance) && horizontalSquared <= .04f;
            SetVisible(visible);
            if (!visible) return;
            _beam.SetPosition(0, origin);
            Vector3 support = _groundPoint + _groundNormal * .01f;
            _beam.SetPosition(1, support);
            _disc.transform.rotation = Quaternion.FromToRotation(Vector3.forward, _groundNormal);
            Vector3 right = _disc.transform.right, up = _disc.transform.up;
            for (int i = 0; i < DiscSegments; ++i)
            {
                float angle = i * (2f * Mathf.PI / DiscSegments);
                _disc.SetPosition(i, support + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * (_discRadius * .5f));
            }
        }

        private void SetVisible(bool visible)
        {
            if (_beam) _beam.enabled = visible;
            if (_disc) _disc.enabled = visible;
        }

        private void OnDisable() { _hasGround = false; SetVisible(false); }
    }
}
