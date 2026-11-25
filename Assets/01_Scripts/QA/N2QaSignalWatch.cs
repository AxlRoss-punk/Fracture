namespace Fracture.QA
{
    /// <summary>Momentos observados de un Centinela, independientes del objetivo actual de la cámara.</summary>
    internal sealed class N2QaSignalWatch
    {
        internal string Target { get; private set; }
        internal string Moment { get; private set; }
        internal bool Complete { get { return _phase == 2; } }
        private int _phase;
        internal N2QaSignalWatch(string target, string moment)
        {
            if (target != "S1" && target != "S2") throw new System.ArgumentException("Watch requiere Centinela.");
            Target = target; Moment = moment;
        }
        internal string Advance(bool adhered, bool neutralized)
        {
            if (Complete) return null;
            if (Moment == "impacto" && neutralized)
            { _phase = 2; return "neutralizado"; }
            if (_phase == 0 && adhered)
            { _phase = 1; return Moment == "impacto" ? "antes-impacto" : Moment + "-adherido"; }
            if (_phase == 1 && !adhered && Moment != "impacto")
            { _phase = 2; return Moment + "-vencido"; }
            return null;
        }
    }
}
