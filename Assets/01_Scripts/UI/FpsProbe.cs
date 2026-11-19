using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.UI
{
    /// <summary>
    /// Sonda de rendimiento para el ejecutable (F4-05). Solo se activa con -fracture-fps &lt;segundos&gt;; si no, se
    /// destruye y no cuesta nada. Tras un calentamiento (-fracture-fps-warmup, 10 s por defecto) registra cada frame
    /// (Time.unscaledDeltaTime) durante la ventana pedida y escribe un CSV y un resumen en la carpeta del registro
    /// (Application.persistentDataPath) con N, duración, FPS medio, peor frame, p99 y frames &gt; 20 ms. Las pérdidas de
    /// foco se cuentan y marcan la ventana como no válida. Sobrevive a los cambios de escena.
    /// </summary>
    public sealed class FpsProbe : MonoBehaviour
    {
        // QA-N1b optativo: el calentamiento empieza con composición y carga listas.
        public static System.Func<bool> QaReady;
        private bool _qaWait;
        private string _output;
        private float _window, _warmup = 10f;
        private float _elapsedWarmup, _elapsed;
        private bool _measuring, _done;
        private int _focusLosses;
        // Relevo 2 R2-02/R2-03: conservar las condiciones iniciales y cualquier invalidez de la ventana.
        private bool _startedFocused, _sawUnfocused;
        private int _sceneChanges;
        private string _initialScene;
        private readonly List<float> _deltas = new List<float>(20000);
        private string _label = "fps";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            float window = 0f, warmup = 10f;
            string label = "fps";
            string output = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-fracture-fps") float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out window);
                if (args[i] == "-fracture-fps-warmup") float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out warmup);
                if (args[i] == "-fracture-fps-label") label = args[i + 1];
                if (args[i] == "-fracture-fps-out") output = args[i + 1];
            }
            if (window <= 0f) return;
            var go = new GameObject("FpsProbe");
            DontDestroyOnLoad(go);
            var probe = go.AddComponent<FpsProbe>();
            probe._window = window;
            probe._warmup = Mathf.Max(0f, warmup);
            probe._label = label;
            probe._output = output;
            probe._qaWait = System.Array.IndexOf(args, "-fracture-fps-qa-wait") >= 0;
            Debug.Log("[FPS] sonda activa: calentamiento " + probe._warmup + " s, ventana " + window + " s, etiqueta " + label);
        }

        // Relevo 2 R2-03: una sonda persistente no debe certificar una mezcla de menú y misión.
        private void OnEnable() => SceneManager.activeSceneChanged += OnActiveSceneChanged;
        private void OnDisable() => SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        private void OnActiveSceneChanged(Scene previous, Scene current)
        {
            if (_measuring && !_done) ++_sceneChanges;
        }

        private void OnApplicationFocus(bool focus)
        {
            if (_measuring && !_done && !focus) { ++_focusLosses; _sawUnfocused = true; }
        }

        private void Update()
        {
            if (_done) return;
            float delta = Time.unscaledDeltaTime;
            if (!_measuring)
            {
                if (_qaWait && (QaReady == null || !QaReady())) return;
                _elapsedWarmup += delta;
                if (_elapsedWarmup < _warmup) return;
                // Relevo 2 R2-02: el callback no registra una pérdida anterior al inicio de la ventana.
                _startedFocused = Application.isFocused;
                _sawUnfocused = !_startedFocused;
                _initialScene = SceneManager.GetActiveScene().name;
                _measuring = true;
                Debug.Log("[FPS] midiendo en la escena " + SceneManager.GetActiveScene().name);
                return; // el primer frame de la ventana empieza en el siguiente
            }
            // Relevo 2 R2-02: comprobar también el estado observado, no solo sus transiciones.
            _sawUnfocused |= !Application.isFocused;
            _deltas.Add(delta);
            _elapsed += delta;
            if (_elapsed >= _window) Finish();
        }

        private void Finish()
        {
            _done = true;
            int n = _deltas.Count;
            var sorted = new List<float>(_deltas);
            sorted.Sort();
            double duration = 0; float worst = 0f; int over20 = 0;
            foreach (float d in _deltas) { duration += d; if (d > worst) worst = d; if (d > 0.020f) ++over20; }
            float p99 = n > 0 ? sorted[Mathf.Clamp(Mathf.CeilToInt(0.99f * n) - 1, 0, n - 1)] : 0f;
            float p95 = n > 0 ? sorted[Mathf.Clamp(Mathf.CeilToInt(0.95f * n) - 1, 0, n - 1)] : 0f;
            double mean = duration > 0 ? n / duration : 0;
            string scene = SceneManager.GetActiveScene().name;
            string summary = string.Format(CultureInfo.InvariantCulture,
                "etiqueta={0} escena={1} N={2} duracion_s={3:F3} fps_medio={4:F1} peor_ms={5:F2} fps_min={6:F1} p99_ms={7:F2} frames_mas_20ms={8} perdidas_foco={9} valida={10} vsync={11} target={12} resolucion={13}x{14} foco_inicial={15} cambios_escena={16} escena_inicial={17}",
                _label, scene, n, duration, mean, worst * 1000f, worst > 0 ? 1f / worst : 0f, p99 * 1000f, over20, _focusLosses,
                !_sawUnfocused && _sceneChanges == 0 ? "si" : "no", QualitySettings.vSyncCount, Application.targetFrameRate, Screen.width, Screen.height,
                _startedFocused ? "si" : "no", _sceneChanges, _initialScene);
            summary += " p95_ms=" + (p95 * 1000f).ToString("F2", CultureInfo.InvariantCulture);
            Debug.Log("[FPS] " + summary);
            try
            {
                string folder = string.IsNullOrEmpty(_output) ? Application.persistentDataPath : _output;
                Directory.CreateDirectory(folder);
                var csv = new StringBuilder("frame,delta_s\n");
                for (int i = 0; i < n; i++) csv.Append(i).Append(',').Append(_deltas[i].ToString("F6", CultureInfo.InvariantCulture)).Append('\n');
                File.WriteAllText(Path.Combine(folder, "fps_" + _label + ".csv"), csv.ToString());
                File.WriteAllText(Path.Combine(folder, "fps_" + _label + "_resumen.txt"), summary + "\n");
            }
            catch (IOException exception) { Debug.LogWarning("[FPS] no se pudo escribir el CSV: " + exception.Message); }
        }
    }
}
