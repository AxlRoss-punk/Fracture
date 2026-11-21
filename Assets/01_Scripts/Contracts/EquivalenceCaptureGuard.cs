namespace Fracture.QA
{
    /// <summary>La composición se fija al enlazar; un avatar retirado jamás convierte red en Offline.</summary>
    public static class EquivalenceCaptureGuard
    {
        public static bool CanCapture(bool network, bool scene, bool avatar, bool mission, bool offline)
            => scene && (network ? avatar && mission : offline);
    }
}
