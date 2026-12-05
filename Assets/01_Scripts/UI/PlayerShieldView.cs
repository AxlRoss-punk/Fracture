using Fracture.Contracts;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fracture.UI
{
    /// <summary>Holograma sin collider. No consulta input, durabilidad ni reglas de juego.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerShieldView : MonoBehaviour
    {
        [SerializeField] private Material _material;
        private Material _ownedMaterial;
        private Mesh _mesh;
        private GameObject _quad;
        private Transform _aim;
        private Vector3 _direction = Vector3.forward;
        private Collider _ownerCollider;
        public void SetAimSource(Transform aim) => _aim = aim;
        public void SetDirection(Vector3 direction) => _direction = direction;
        public void Present(PlayerShieldSnapshot snapshot)
        {
            bool active = snapshot.Available && snapshot.Active && snapshot.Charges > 0;
            if (active && !_quad) CreateQuad();
            if (_quad) _quad.SetActive(active);
        }
        private void CreateQuad()
        {
            _ownerCollider = GetComponent<Collider>();
            _quad = new GameObject("ShieldHologram", typeof(MeshFilter), typeof(MeshRenderer));
            _quad.transform.SetParent(transform, false);
            _mesh = new Mesh { name = "D060 Shield Quad" };
            _mesh.vertices = new[] { new Vector3(-.7f, -.8f, 0), new Vector3(.7f, -.8f, 0), new Vector3(-.7f, .8f, 0), new Vector3(.7f, .8f, 0) };
            _mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            _mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 }; _mesh.RecalculateNormals(); _mesh.RecalculateBounds();
            _quad.GetComponent<MeshFilter>().sharedMesh = _mesh;
            if (!_material)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader)
                {
                    _ownedMaterial = new Material(shader);
                    _ownedMaterial.SetColor("_BaseColor", new Color(.05f, .8f, 1f, .18f));
                    _ownedMaterial.SetFloat("_Surface", 1); _ownedMaterial.SetFloat("_ZWrite", 0);
                    _ownedMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    _ownedMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    _ownedMaterial.SetFloat("_Cull", (float)CullMode.Off);
                    _ownedMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    _ownedMaterial.SetOverrideTag("RenderType", "Transparent"); _ownedMaterial.renderQueue = (int)RenderQueue.Transparent;
                }
            }
            var renderer = _quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _material ? _material : _ownedMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }
        private void LateUpdate()
        {
            if (!_quad || !_quad.activeSelf) return;
            var forward = _aim ? _aim.forward : _direction;
            if (forward.sqrMagnitude < .001f) return;
            Vector3 center = _ownerCollider ? _ownerCollider.bounds.center : transform.position;
            _quad.transform.SetPositionAndRotation(center + forward * .8f, Quaternion.LookRotation(forward));
        }
        private void OnDisable() { if (_quad) _quad.SetActive(false); }
        private static void Release(Object value)
        { if (value) { if (Application.isPlaying) Destroy(value); else DestroyImmediate(value); } }
        private void OnDestroy()
        { Release(_ownedMaterial); Release(_mesh); Release(_quad); }
    }
}
