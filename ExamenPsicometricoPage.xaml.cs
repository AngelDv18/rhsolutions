using System.Text.RegularExpressions;

namespace rhsolutions;

public partial class ExamenPsicometricoPage : ContentPage
{
    private readonly Dictionary<Entry, Label> _validationLabels;
    private readonly List<Entry> _puntajeEntries;

    public ExamenPsicometricoPage()
    {
        InitializeComponent();

        // Inicializar diccionario de validaciones
        _validationLabels = new Dictionary<Entry, Label>
        {
            { AnalisisEntry, AnalisisValidation },
            { MemoriaEntry, MemoriaValidation },
            { VelocidadEntry, VelocidadValidation },
            { ExtroversionEntry, ExtroversionValidation },
            { ResponsabilidadEntry, ResponsabilidadValidation },
            { EstabilidadEntry, EstabilidadValidation },
            { LiderazgoEntry, LiderazgoValidation },
            { TrabajoEquipoEntry, TrabajoEquipoValidation },
            { AdaptabilidadEntry, AdaptabilidadValidation },
            { ComunicacionEntry, ComunicacionValidation }
        };

        // Lista de entries de puntaje para facilitar operaciones
        _puntajeEntries = new List<Entry>
        {
            AnalisisEntry, MemoriaEntry, VelocidadEntry,
            ExtroversionEntry, ResponsabilidadEntry, EstabilidadEntry,
            LiderazgoEntry, TrabajoEquipoEntry, AdaptabilidadEntry, ComunicacionEntry
        };

        // Suscribirse a eventos de enfoque para mejorar UX
        foreach (var entry in _puntajeEntries)
        {
            entry.Focused += OnPuntajeEntryFocused;
            entry.Unfocused += OnPuntajeEntryUnfocused;
        }

        // Eventos adicionales para campos de información personal
        NombreEntry.Focused += OnInfoEntryFocused;
        NombreEntry.Unfocused += OnInfoEntryUnfocused;
        PuestoEntry.Focused += OnInfoEntryFocused;
        PuestoEntry.Unfocused += OnInfoEntryUnfocused;

        // Configurar fecha actual
        FechaEntry.Text = DateTime.Now.ToString("dd/MM/yyyy");
    }

    // Validación para campos de edad (solo números, máximo 99)
    private void OnEdadTextChanged(object sender, TextChangedEventArgs e)
    {
        var entry = sender as Entry;
        var newText = e.NewTextValue;

        if (!string.IsNullOrEmpty(newText))
        {
            // Verificar que solo contenga números
            if (!Regex.IsMatch(newText, @"^\d+$"))
            {
                entry.Text = e.OldTextValue;
                return;
            }

            // Verificar rango válido (18-99 años)
            if (int.TryParse(newText, out int edad))
            {
                if (edad < 18)
                {
                    EdadEntry.BackgroundColor = Color.FromArgb("#dc2626");
                }
                else if (edad >= 65)
                {
                    EdadEntry.BackgroundColor = Color.FromArgb("#d97706");
                }
                else
                {
                    EdadEntry.BackgroundColor = Color.FromArgb("#059669");
                }
            }
        }
    }

    // Validación para campos de puntaje (1-10)
    private void OnPuntajeTextChanged(object sender, TextChangedEventArgs e)
    {
        var entry = sender as Entry;
        var newText = e.NewTextValue;
        var validationLabel = _validationLabels[entry];

        if (!string.IsNullOrEmpty(newText))
        {
            // Verificar que solo contenga números
            if (!Regex.IsMatch(newText, @"^\d+$"))
            {
                entry.Text = e.OldTextValue;
                return;
            }

            // Verificar rango válido (1-10)
            if (int.TryParse(newText, out int puntaje))
            {
                if (puntaje < 1 || puntaje > 10)
                {
                    validationLabel.IsVisible = true;
                    entry.BackgroundColor = Colors.LightPink;

                    // Ocultar mensaje de validación después de 3 segundos
                    _ = Task.Delay(3000).ContinueWith(_ =>
                    {
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            validationLabel.IsVisible = false;
                            entry.BackgroundColor = Color.FromArgb("#f9fafb");
                        });
                    });
                }
                else
                {
                    validationLabel.IsVisible = false;
                    entry.BackgroundColor = Color.FromArgb("#f0f9ff");

                    // Calcular resultado automáticamente si hay cambios
                    CalcularResultadoAutomatico();
                }
            }
        }
        else
        {
            validationLabel.IsVisible = false;
            entry.BackgroundColor = Color.FromArgb("#f9fafb");
            CalcularResultadoAutomatico();
        }
    }

    // Eventos de enfoque para campos de puntaje
    private void OnPuntajeEntryFocused(object sender, FocusEventArgs e)
    {
        var entry = sender as Entry;
        entry.BackgroundColor = Color.FromArgb("#dbeafe");
    }

    private void OnPuntajeEntryUnfocused(object sender, FocusEventArgs e)
    {
        var entry = sender as Entry;
        if (string.IsNullOrEmpty(entry.Text))
        {
            entry.BackgroundColor = Color.FromArgb("#f9fafb");
        }
        else if (int.TryParse(entry.Text, out int puntaje) && puntaje >= 1 && puntaje <= 10)
        {
            entry.BackgroundColor = Color.FromArgb("#f0f9ff");
        }
    }

    // Eventos de enfoque para campos de información personal
    private void OnInfoEntryFocused(object sender, FocusEventArgs e)
    {
        var entry = sender as Entry;
        entry.BackgroundColor = Color.FromArgb("#dbeafe");
    }

    private void OnInfoEntryUnfocused(object sender, FocusEventArgs e)
    {
        var entry = sender as Entry;
        entry.BackgroundColor = Color.FromArgb("#f9fafb");
    }

    // Cálculo automático del resultado
    private void CalcularResultadoAutomatico()
    {
        var puntajes = new List<int>();

        foreach (var entry in _puntajeEntries)
        {
            if (!string.IsNullOrEmpty(entry.Text) && int.TryParse(entry.Text, out int puntaje))
            {
                if (puntaje >= 1 && puntaje <= 10)
                {
                    puntajes.Add(puntaje);
                }
            }
        }

        if (puntajes.Count > 0)
        {
            int total = puntajes.Sum();
            double promedio = puntajes.Average();

            PuntajeTotalLabel.Text = $"Puntaje Total: {total} / {puntajes.Count * 10}";
            PromedioLabel.Text = $"Promedio: {promedio:F1} / 10";

            // Determinar evaluación y recomendación
            (string evaluacion, string recomendacion, Color color) = DeterminarEvaluacion(promedio);

            EvaluacionLabel.Text = $"Evaluación: {evaluacion}";
            EvaluacionLabel.TextColor = color;

            RecomendacionLabel.Text = $"Recomendación: {recomendacion}";
        }
    }

    // Determinar evaluación basada en el promedio
    private (string evaluacion, string recomendacion, Color color) DeterminarEvaluacion(double promedio)
    {
        return promedio switch
        {
            >= 9.0 => ("EXCELENTE", "Candidato altamente recomendado", Colors.Green),
            >= 8.0 => ("MUY BUENO", "Candidato recomendado", Color.FromArgb("#059669")),
            >= 7.0 => ("BUENO", "Candidato con potencial", Color.FromArgb("#0891b2")),
            >= 6.0 => ("REGULAR", "Requiere capacitación adicional", Color.FromArgb("#ca8a04")),
            >= 5.0 => ("DEFICIENTE", "No recomendado para el puesto", Color.FromArgb("#dc2626")),
            _ => ("CRÍTICO", "No apto para el puesto", Colors.Red)
        };
    }

    // Botón calcular resultado manual
    private void OnCalcularResultadoClicked(object sender, EventArgs e)
    {
        // Verificar que se haya completado la información básica
        if (string.IsNullOrWhiteSpace(NombreEntry.Text))
        {
            DisplayAlert("Error", "Debe ingresar el nombre del candidato", "OK");
            NombreEntry.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(EdadEntry.Text))
        {
            DisplayAlert("Error", "Debe ser mayor de 18 años para ser un candidato", "OK");
            NombreEntry.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(PuestoEntry.Text))
        {
            DisplayAlert("Error", "Debe ingresar el puesto al que aspira", "OK");
            PuestoEntry.Focus();
            return;
        }

        // Verificar que se hayan ingresado al menos 8 de 10 puntajes
        var puntajesValidos = _puntajeEntries.Count(entry =>
            !string.IsNullOrEmpty(entry.Text) &&
            int.TryParse(entry.Text, out int puntaje) &&
            puntaje >= 1 && puntaje <= 10);

        if (puntajesValidos < 8)
        {
            DisplayAlert("Advertencia",
                $"Se recomienda completar al menos 8 de 10 evaluaciones. Actualmente: {puntajesValidos}/10",
                "OK");
        }

        CalcularResultadoAutomatico();

        // Mostrar resultado detallado
        MostrarResultadoDetallado();
    }


    // Mostrar resultado detallado
    private async void MostrarResultadoDetallado()
    {
        var puntajes = new Dictionary<string, int>();
        string[] categorias = {
            "Análisis", "Memoria", "Velocidad", "Extroversión",
            "Responsabilidad", "Estabilidad", "Liderazgo",
            "Trabajo en Equipo", "Adaptabilidad", "Comunicación"
        };

        for (int i = 0; i < _puntajeEntries.Count; i++)
        {
            if (!string.IsNullOrEmpty(_puntajeEntries[i].Text) &&
                int.TryParse(_puntajeEntries[i].Text, out int puntaje))
            {
                puntajes[categorias[i]] = puntaje;
            }
        }

        if (puntajes.Count > 0)
        {
            var detalle = string.Join("\n", puntajes.Select(p => $"• {p.Key}: {p.Value}/10"));
            var promedio = puntajes.Values.Average();

            await DisplayAlert("Resultado Detallado",
                $"Candidato: {NombreEntry.Text}\n" +
                $"Edad: {EdadEntry.Text}\n"+
                $"Puesto: {PuestoEntry.Text}\n\n" +
                $"Puntuaciones:\n{detalle}\n\n" +
                $"Promedio General: {promedio:F1}/10\n" +
                $"Evaluación: {DeterminarEvaluacion(promedio).evaluacion}",
                "OK");
        }
    }

    // Botón limpiar todo
    private void OnLimpiarTodoClicked(object sender, EventArgs e)
    {
        // Limpiar información personal
        NombreEntry.Text = string.Empty;
        EdadEntry.Text = string.Empty;
        PuestoEntry.Text = string.Empty;

        // Limpiar todos los puntajes
        foreach (var entry in _puntajeEntries)
        {
            entry.Text = string.Empty;
            entry.BackgroundColor = Color.FromArgb("#f9fafb");
        }

        // Ocultar todas las validaciones
        foreach (var validation in _validationLabels.Values)
        {
            validation.IsVisible = false;
        }

        // Limpiar observaciones
        ObservacionesEditor.Text = string.Empty;

        // Limpiar resultados
        PuntajeTotalLabel.Text = "Puntaje Total: -- / 100";
        PromedioLabel.Text = "Promedio: -- / 10";
        EvaluacionLabel.Text = "Evaluación: --";
        RecomendacionLabel.Text = "Recomendación: --";
        EvaluacionLabel.TextColor = Color.FromArgb("#059669");

        // Restaurar fecha
        FechaEntry.Text = DateTime.Now.ToString("dd/MM/yyyy");

        DisplayAlert("Éxito", "Todos los campos han sido limpiados", "OK");
    }

    // Botón guardar
    private async void OnGuardarClicked(object sender, EventArgs e)
    {
        // Verificar información mínima requerida
        if (string.IsNullOrWhiteSpace(NombreEntry.Text))
        {
            await DisplayAlert("Error", "Debe ingresar el nombre del candidato", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(EdadEntry.Text))
        {
            await DisplayAlert("Error", "Debe ser mayor de 18 años para ser un candidato", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(PuestoEntry.Text))
        {
            await DisplayAlert("Error", "Debe ingresar el puesto al que aspira", "OK");
            return;
        }

        // Contar puntajes válidos
        var puntajesValidos = _puntajeEntries.Count(entry =>
            !string.IsNullOrEmpty(entry.Text) &&
            int.TryParse(entry.Text, out int puntaje) &&
            puntaje >= 1 && puntaje <= 10);

        if (puntajesValidos < 5)
        {
            await DisplayAlert("Error",
                "Debe completar al menos 5 evaluaciones para guardar el examen",
                "OK");
            return;
        }

        try
        {
            // Simular guardado (aquí podrías integrar con una base de datos)
            await Task.Delay(1000); // Simular tiempo de procesamiento

            // Crear resumen del examen
            var resumen = CrearResumenExamen();

            // Mostrar confirmación de guardado
            bool confirmar = await DisplayAlert("Confirmar Guardado",
                $"¿Desea guardar el examen psicométrico?\n\n{resumen}",
                "Guardar", "Cancelar");

            if (confirmar)
            {
                // Aquí implementarías la lógica real de guardado
                // Por ejemplo: await _database.GuardarExamenAsync(examen);

                await DisplayAlert("Éxito",
                    "El examen psicométrico ha sido guardado correctamente",
                    "OK");

                // Opcional: Limpiar formulario después de guardar
                // OnLimpiarTodoClicked(sender, e);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error",
                $"Error al guardar el examen: {ex.Message}",
                "OK");
        }
    }

    // Crear resumen del examen para mostrar en confirmación
    private string CrearResumenExamen()
    {
        var puntajes = new List<int>();
        foreach (var entry in _puntajeEntries)
        {
            if (!string.IsNullOrEmpty(entry.Text) && int.TryParse(entry.Text, out int puntaje))
            {
                if (puntaje >= 1 && puntaje <= 10)
                {
                    puntajes.Add(puntaje);
                }
            }
        }

        double promedio = puntajes.Count > 0 ? puntajes.Average() : 0;
        string evaluacion = DeterminarEvaluacion(promedio).evaluacion;

        return $"Candidato: {NombreEntry.Text}\n" +
               $"Edad: {EdadEntry.Text}\n" +
               $"Puesto: {PuestoEntry.Text}\n" +
               $"Evaluaciones completadas: {puntajes.Count}/10\n" +
               $"Promedio: {promedio:F1}/10\n" +
               $"Evaluación: {evaluacion}";
    }

    // Método auxiliar para obtener datos del examen (para futuras integraciones)
    public ExamenPsicometricoData ObtenerDatosExamen()
    {
        return new ExamenPsicometricoData
        {
            Nombre = NombreEntry.Text,
            Edad = int.TryParse(EdadEntry.Text, out int edad) ? edad : 0,
            Puesto = PuestoEntry.Text,
            FechaEvaluacion = DateTime.Now,
            CapacidadAnalisis = int.TryParse(AnalisisEntry.Text, out int analisis) ? analisis : 0,
            MemoriaTrabajo = int.TryParse(MemoriaEntry.Text, out int memoria) ? memoria : 0,
            VelocidadProcesamiento = int.TryParse(VelocidadEntry.Text, out int velocidad) ? velocidad : 0,
            Extroversion = int.TryParse(ExtroversionEntry.Text, out int extroversion) ? extroversion : 0,
            Responsabilidad = int.TryParse(ResponsabilidadEntry.Text, out int responsabilidad) ? responsabilidad : 0,
            EstabilidadEmocional = int.TryParse(EstabilidadEntry.Text, out int estabilidad) ? estabilidad : 0,
            Liderazgo = int.TryParse(LiderazgoEntry.Text, out int liderazgo) ? liderazgo : 0,
            TrabajoEquipo = int.TryParse(TrabajoEquipoEntry.Text, out int equipo) ? equipo : 0,
            Adaptabilidad = int.TryParse(AdaptabilidadEntry.Text, out int adaptabilidad) ? adaptabilidad : 0,
            Comunicacion = int.TryParse(ComunicacionEntry.Text, out int comunicacion) ? comunicacion : 0,
            Observaciones = ObservacionesEditor.Text
        };
    }
}

// Clase para representar los datos del examen psicométrico
public class ExamenPsicometricoData
{
    public string Nombre { get; set; } = string.Empty;
    public int Edad { get; set; }
    public string Puesto { get; set; } = string.Empty;
    public DateTime FechaEvaluacion { get; set; }
    public int CapacidadAnalisis { get; set; }
    public int MemoriaTrabajo { get; set; }
    public int VelocidadProcesamiento { get; set; }
    public int Extroversion { get; set; }
    public int Responsabilidad { get; set; }
    public int EstabilidadEmocional { get; set; }
    public int Liderazgo { get; set; }
    public int TrabajoEquipo { get; set; }
    public int Adaptabilidad { get; set; }
    public int Comunicacion { get; set; }
    public string Observaciones { get; set; } = string.Empty;

    // Propiedades calculadas
    public double PromedioGeneral => ObtenerPuntajes().Average();
    public int PuntajeTotal => ObtenerPuntajes().Sum();
    public string Evaluacion => DeterminarEvaluacion();

    private List<int> ObtenerPuntajes()
    {
        var puntajes = new List<int>();
        if (CapacidadAnalisis > 0) puntajes.Add(CapacidadAnalisis);
        if (MemoriaTrabajo > 0) puntajes.Add(MemoriaTrabajo);
        if (VelocidadProcesamiento > 0) puntajes.Add(VelocidadProcesamiento);
        if (Extroversion > 0) puntajes.Add(Extroversion);
        if (Responsabilidad > 0) puntajes.Add(Responsabilidad);
        if (EstabilidadEmocional > 0) puntajes.Add(EstabilidadEmocional);
        if (Liderazgo > 0) puntajes.Add(Liderazgo);
        if (TrabajoEquipo > 0) puntajes.Add(TrabajoEquipo);
        if (Adaptabilidad > 0) puntajes.Add(Adaptabilidad);
        if (Comunicacion > 0) puntajes.Add(Comunicacion);
        return puntajes;
    }

    private string DeterminarEvaluacion()
    {
        var puntajes = ObtenerPuntajes();
        if (puntajes.Count == 0) return "SIN EVALUAR";

        double promedio = puntajes.Average();
        return promedio switch
        {
            >= 9.0 => "EXCELENTE",
            >= 8.0 => "MUY BUENO",
            >= 7.0 => "BUENO",
            >= 6.0 => "REGULAR",
            >= 5.0 => "DEFICIENTE",
            _ => "CRÍTICO"
        };
    }
}