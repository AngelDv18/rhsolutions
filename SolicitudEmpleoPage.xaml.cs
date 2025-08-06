using Microsoft.Maui.ApplicationModel.Communication;
using System.Text;
using System.Globalization;
using System.Text.RegularExpressions;
using MauiColor = Microsoft.Maui.Graphics.Color;


namespace rhsolutions;

public partial class SolicitudEmpleoPage : ContentPage
{
    private bool _formateandoTelefono = false;
    private bool _formateandoSalario = false;
    public List<string> LadasMexicanas { get; set; }

    public SolicitudEmpleoPage()
    {
        InitializeComponent();
        ConfigurarFechas();
        ConfigurarValidacionEnTiempoReal();
        ConfigurarEventosAdicionales();
        LadasMexicanas = new List<string> { "55", "33", "81", "656", "614", "999", "744", "998", "662", "222", "444", "818", "229", "993", "961" };
        BindingContext = this;
    }

    #region Configuración Inicial

    private void ConfigurarFechas()
    {
        // Configurar fecha de nacimiento (18-65 años)
        var fechaMaxima = DateTime.Now.AddYears(-15);
        var fechaMinima = DateTime.Now.AddYears(-100);

        FechaNacimientoPicker.MaximumDate = fechaMaxima;
        FechaNacimientoPicker.MinimumDate = fechaMinima;
        FechaNacimientoPicker.Date = fechaMaxima.AddYears(-5); // Por defecto 23 años

        // Configurar fecha de disponibilidad
        DisponibilidadPicker.MinimumDate = DateTime.Today;
        DisponibilidadPicker.Date = DateTime.Today.AddDays(15); // Por defecto 15 días

        // Actualizar edad cuando cambie la fecha de nacimiento
        FechaNacimientoPicker.DateSelected += (sender, e) => ActualizarEdad();
        ActualizarEdad();
    }

    private void ConfigurarValidacionEnTiempoReal()
    {
        // Validación en tiempo real para email
        EmailEntry.TextChanged += (sender, e) => ValidarEmail();

        // Validación en tiempo real para teléfono
        TelefonoEntry.TextChanged += (sender, e) => ValidarTelefono();

        // Formateo automático de salario
        SalarioEntry.TextChanged += (sender, e) => FormatearSalario();

        // Validación de nombre
        NombreEntry.TextChanged += (sender, e) => ValidarNombre();
    }

    private void ConfigurarEventosAdicionales()
    {
        // Evento para cuando cambie la LADA seleccionada
        LadaPicker.SelectedIndexChanged += (sender, e) => ValidarTelefono();

        // Eventos para idiomas
        InglesCheckBox.CheckedChanged += (sender, e) =>
        {
            NivelInglesPicker.IsVisible = e.Value;
        };

        OtroIdiomaCheckBox.CheckedChanged += (sender, e) =>
        {
            OtroIdiomaEntry.IsVisible = e.Value;
            if (!e.Value)
                OtroIdiomaEntry.Text = string.Empty;
        };
    }

    #endregion

    #region Validaciones en Tiempo Real

    private void ValidarEmail()
    {
        var email = EmailEntry.Text?.Trim().ToLower();
        if (string.IsNullOrEmpty(email))
        {
            // Sin entrada: color neutro
            EmailEntry.BackgroundColor = MauiColor.FromArgb("#f8fafc");
            return;
        }

        // Regex general para usuario@dominio
        var match = Regex.Match(email,
            @"^(?<usuario>[a-zA-Z0-9._%+-]+)@(?<dominio>[a-zA-Z0-9.-]+\.[a-zA-Z]{2,})$");
        if (!match.Success)
        {
            // Formato inválido
            EmailEntry.BackgroundColor = MauiColor.FromArgb("#fef2f2"); // Rojo claro
            return;
        }

        // Lista blanca de dominios
        var dominiosValidos = new[] { "gmail.com", "hotmail.com", "outlook.com", "yahoo.com", "live.com" };
        var dominio = match.Groups["dominio"].Value;

        if (dominiosValidos.Contains(dominio))
        {
            // Dominio permitido
            EmailEntry.BackgroundColor = MauiColor.FromArgb("#f0fdf4"); // Verde claro
        }
        else
        {
            // Dominio no permitido
            EmailEntry.BackgroundColor = MauiColor.FromArgb("#fef2f2"); // Rojo claro
        }
    }
    private void ValidarTelefono()
    {
        if (_formateandoTelefono) return;
        _formateandoTelefono = true;

        try
        {
            var numeroIngresado = TelefonoEntry.Text?.Trim() ?? string.Empty;
            var ladaSeleccionada = LadaPicker.SelectedItem?.ToString();

            // Limpiar el número de cualquier carácter no numérico
            var numeroLimpio = Regex.Replace(numeroIngresado, @"[^\d]", "");

            // Si no hay LADA seleccionada
            if (string.IsNullOrEmpty(ladaSeleccionada))
            {
                TelefonoEntry.BackgroundColor = Color.FromArgb("#fef2f2");
                TelefonoCompletoLabel.IsVisible = false;
                return;
            }

            // Extraer solo el código de la LADA (antes del guión)
            var codigoLada = ladaSeleccionada.Split(' ')[0];

            // Si el número ingresado está vacío
            if (string.IsNullOrEmpty(numeroLimpio))
            {
                TelefonoEntry.BackgroundColor = Color.FromArgb("#f8fafc");
                TelefonoCompletoLabel.IsVisible = false;
                return;
            }

            // Limitar la longitud según la LADA
            int longitudMaxima = 10 - codigoLada.Length;
            if (numeroLimpio.Length > longitudMaxima)
            {
                numeroLimpio = numeroLimpio.Substring(0, longitudMaxima);
                TelefonoEntry.Text = numeroLimpio;
            }

            // Validar longitud completa del teléfono
            var telefonoCompleto = codigoLada + numeroLimpio;

            if (telefonoCompleto.Length == 10 && numeroLimpio.Length == longitudMaxima)
            {
                // Teléfono válido
                TelefonoEntry.BackgroundColor = Color.FromArgb("#f0fdf4"); // Verde claro

                // Mostrar el número completo formateado
                var telefonoFormateado = FormatearNumeroCompleto(codigoLada, numeroLimpio);
                TelefonoCompletoLabel.Text = $"📱 Número completo: {telefonoFormateado}";
                TelefonoCompletoLabel.IsVisible = true;
            }
            else
            {
                // Teléfono incompleto
                TelefonoEntry.BackgroundColor = Color.FromArgb("#fffbeb"); // Amarillo claro

                // Mostrar progreso
                TelefonoCompletoLabel.Text = $"📱 {codigoLada}{numeroLimpio} ({telefonoCompleto.Length}/10 dígitos)";
                TelefonoCompletoLabel.TextColor = Color.FromArgb("#d97706");
                TelefonoCompletoLabel.IsVisible = true;
            }
        }
        finally
        {
            _formateandoTelefono = false;
        }
    }

    private string FormatearNumeroCompleto(string lada, string numero)
    {
        if (string.IsNullOrEmpty(numero)) return $"({lada}) ";

        // Formatear según la longitud del número
        if (numero.Length >= 7)
        {
            return $"({lada}) {numero.Substring(0, 3)}-{numero.Substring(3)}";
        }
        else if (numero.Length >= 3)
        {
            return $"({lada}) {numero.Substring(0, 3)}-{numero.Substring(3)}";
        }
        else
        {
            return $"({lada}) {numero}";
        }
    }

    private void ValidarNombre()
    {
        var nombre = NombreEntry.Text?.Trim();
        if (string.IsNullOrEmpty(nombre))
        {
            NombreEntry.BackgroundColor = Color.FromArgb("#f8fafc");
            return;
        }

        // Validar que solo contenga letras y espacios
        var regexNombre = new Regex(@"^[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ\s]+$");
        if (!regexNombre.IsMatch(nombre))
        {
            NombreEntry.BackgroundColor = Color.FromArgb("#fef2f2");
            return;
        }

        var palabras = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (palabras.Length >= 2 && palabras.All(p => p.Length >= 2))
        {
            NombreEntry.BackgroundColor = Color.FromArgb("#f0fdf4");
        }
        else
        {
            NombreEntry.BackgroundColor = Color.FromArgb("#fef2f2");
        }
    }

    private void FormatearSalario()
    {
        if (_formateandoSalario) return;
        _formateandoSalario = true;

        try
        {
            var salarioTexto = SalarioEntry.Text?.Replace("$", "").Replace(",", "").Trim();

            if (string.IsNullOrEmpty(salarioTexto))
            {
                SalarioEntry.BackgroundColor = Color.FromArgb("#f8fafc");
                return;
            }

            if (decimal.TryParse(salarioTexto, out decimal valor))
            {
                // Límite máximo para evitar valores absurdos
                if (valor >= 1000 && valor <= 999999)
                {
                    var formato = valor.ToString("C0", new CultureInfo("es-MX"));
                    if (SalarioEntry.Text != formato)
                    {
                        SalarioEntry.Text = formato;
                    }
                    SalarioEntry.BackgroundColor = Color.FromArgb("#f0fdf4");
                }
                else
                {
                    SalarioEntry.BackgroundColor = Color.FromArgb("#fef2f2");
                }
            }
            else
            {
                SalarioEntry.BackgroundColor = Color.FromArgb("#fef2f2");
            }
        }
        finally
        {
            _formateandoSalario = false;
        }
    }

    private void ActualizarEdad()
    {
        var edad = CalcularEdad(FechaNacimientoPicker.Date);
        EdadLabel.Text = $"Edad: {edad} años";

        if (edad <= 18)
        {
            EdadLabel.TextColor = Color.FromArgb("#dc2626");
        }
        else if (edad >= 65)
        {
            EdadLabel.TextColor = Color.FromArgb("#d97706");
        }
        else
        {
            EdadLabel.TextColor = Color.FromArgb("#059669");
        }
    }

    #endregion

    #region Eventos de Controles

    private void OnDisponibilidadChanged(object sender, CheckedChangedEventArgs e)
    {
        FechaDisponibilidadLayout.IsVisible = !e.Value;

        if (e.Value)
        {
            DisponibilidadPicker.Date = DateTime.Today;
        }
        else
        {
            DisponibilidadPicker.Date = DateTime.Today.AddDays(15);
        }
    }

    #endregion

    #region Validación de Formulario

    private ValidationResult ValidarFormulario()
    {
        var errores = new List<string>();

        // Validar nombre completo
        if (string.IsNullOrWhiteSpace(NombreEntry.Text))
        {
            errores.Add("• El nombre completo es requerido");
        }
        else
        {
            var regexNombre = new Regex(@"^[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ\s]+$");
            if (!regexNombre.IsMatch(NombreEntry.Text.Trim()))
            {
                errores.Add("• El nombre solo debe contener letras y espacios");
            }
            else
            {
                var palabras = NombreEntry.Text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (palabras.Length < 2)
                {
                    errores.Add("• Debe ingresar al menos nombre y apellido");
                }
            }
        }

        // Validar email
        if (string.IsNullOrWhiteSpace(EmailEntry.Text))
        {
            errores.Add("• El correo electrónico es requerido");
        }
        else
        {
            var regexEmail = new Regex(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$");
            if (!regexEmail.IsMatch(EmailEntry.Text.Trim()))
            {
                errores.Add("• El formato del correo electrónico no es válido");
            }
        }

        // Validar teléfono
        if (LadaPicker.SelectedIndex == -1)
        {
            errores.Add("• Debe seleccionar una LADA");
        }
        else if (string.IsNullOrWhiteSpace(TelefonoEntry.Text))
        {
            errores.Add("• El número de teléfono es requerido");
        }
        else
        {
            var ladaSeleccionada = LadaPicker.SelectedItem.ToString().Split(' ')[0];
            var numeroLimpio = Regex.Replace(TelefonoEntry.Text, @"[^\d]", "");
            var telefonoCompleto = ladaSeleccionada + numeroLimpio;

            if (telefonoCompleto.Length != 10)
            {
                errores.Add("• El teléfono debe tener exactamente 10 dígitos en total");
            }
        }

        // Validar edad
        var edad = CalcularEdad(FechaNacimientoPicker.Date);
        if (edad <= 18)
        {
            errores.Add("• Debe ser mayor de 18 años para aplicar");
        }
        else if (edad >= 65)
        {
            errores.Add("• La edad máxima permitida es 65 años");
        }

        // Validar puesto deseado
        if (string.IsNullOrWhiteSpace(PuestoEntry.Text))
        {
            errores.Add("• El puesto deseado es requerido");
        }

        // Validar área de trabajo
        if (AreaTrabajoPicker.SelectedIndex == -1)
        {
            errores.Add("• Debe seleccionar un área de trabajo");
        }

        // Validar salario
        if (string.IsNullOrWhiteSpace(SalarioEntry.Text))
        {
            errores.Add("• El salario esperado es requerido");
        }
        else
        {
            var salarioLimpio = SalarioEntry.Text.Replace("$", "").Replace(",", "");
            if (!decimal.TryParse(salarioLimpio, out decimal salario) || salario <= 0)
            {
                errores.Add("• El salario debe ser un número válido mayor a cero");
            }
            else if (salario <= 5000)
            {
                errores.Add("• El salario mínimo debe ser de $5,000");
            }
        }

        // Validar educación
        if (EducacionPicker.SelectedIndex == -1)
        {
            errores.Add("• Debe seleccionar un nivel de estudios");
        }

        // Validar modalidad de trabajo
        if (ModalidadPicker.SelectedIndex == -1)
        {
            errores.Add("• Debe seleccionar una modalidad de trabajo");
        }

        return new ValidationResult
        {
            IsValid = errores.Count == 0,
            Errors = errores
        };
    }

    #endregion

    #region Eventos de Botones

    private async void OnLimpiarClicked(object sender, EventArgs e)
    {
        bool confirmar = await DisplayAlert(
            "Confirmar",
            "¿Está seguro de que desea limpiar todos los campos del formulario?",
            "Sí",
            "No");

        if (confirmar)
        {
            await LimpiarFormulario();
        }
    }

    private async Task LimpiarFormulario()
    {
        LimpiarButton.Text = "🔄 Limpiando...";
        LimpiarButton.IsEnabled = false;

        await Task.Delay(500);

        // Limpiar todos los campos
        NombreEntry.Text = string.Empty;
        EmailEntry.Text = string.Empty;
        TelefonoEntry.Text = string.Empty;
        PuestoEntry.Text = string.Empty;
        SalarioEntry.Text = string.Empty;
        ExperienciaEditor.Text = string.Empty;
        InstitucionEntry.Text = string.Empty;
        CarreraEntry.Text = string.Empty;
        HabilidadesEditor.Text = string.Empty;
        OtroIdiomaEntry.Text = string.Empty;

        // Resetear controles
        FechaNacimientoPicker.Date = DateTime.Now.AddYears(-23);
        LadaPicker.SelectedIndex = -1;
        AreaTrabajoPicker.SelectedIndex = -1;
        EducacionPicker.SelectedIndex = -1;
        ModalidadPicker.SelectedIndex = -1;
        DisponibilidadCheckBox.IsChecked = false;
        DisponibilidadPicker.Date = DateTime.Today.AddDays(15);
        InglesCheckBox.IsChecked = false;
        OtroIdiomaCheckBox.IsChecked = false;

        // Ocultar controles condicionales
        NivelInglesPicker.IsVisible = false;
        OtroIdiomaEntry.IsVisible = false;
        TelefonoCompletoLabel.IsVisible = false;

        // Ocultar resultado
        ResultadoFrame.IsVisible = false;

        // Resetear colores de fondo
        ResetearColoresFondo();

        // Restaurar botón
        LimpiarButton.Text = "🗑️ Limpiar Formulario";
        LimpiarButton.IsEnabled = true;

        await DisplayAlert("✅ Completado", "El formulario ha sido limpiado correctamente.", "OK");
    }

    private void ResetearColoresFondo()
    {
        var colorDefault = Color.FromArgb("#f8fafc");
        NombreEntry.BackgroundColor = colorDefault;
        EmailEntry.BackgroundColor = colorDefault;
        TelefonoEntry.BackgroundColor = colorDefault;
        SalarioEntry.BackgroundColor = colorDefault;
    }

    private async void OnEnviarClicked(object sender, EventArgs e)
    {
        ResultadoFrame.IsVisible = false;
        EnviarButton.Text = "📤 Enviando...";
        EnviarButton.IsEnabled = false;

        await Task.Delay(1000);

        try
        {
            var validacion = ValidarFormulario();

            if (!validacion.IsValid)
            {
                await MostrarErrores(validacion.Errors);
            }
            else
            {
                await ProcesarSolicitud();

                // ─── Aquí arrancamos el email ───
                var sb = new StringBuilder();
                sb.AppendLine("📄 Solicitud de Empleo");
                sb.AppendLine($"Nombre: {NombreEntry.Text}");
                sb.AppendLine($"Email: {EmailEntry.Text}");
                sb.AppendLine($"Teléfono: {LadaPicker.SelectedItem}-{TelefonoEntry.Text}");
                sb.AppendLine($"Fecha de Nacimiento: {FechaNacimientoPicker.Date:dd/MM/yyyy}");
                sb.AppendLine($"Área de Trabajo: {AreaTrabajoPicker.SelectedItem}");
                sb.AppendLine($"Salario Esperado: {SalarioEntry.Text}");
                sb.AppendLine($"Puesto Deseado: {PuestoEntry.Text}");
                sb.AppendLine();
                sb.AppendLine("📝 Experiencia Previa:");
                sb.AppendLine(ExperienciaEditor.Text);
                sb.AppendLine();
                sb.AppendLine("🎓 Educación:");
                sb.AppendLine($"{EducacionPicker.SelectedItem} en {InstitucionEntry.Text}, {CarreraEntry.Text}");
                sb.AppendLine();
                sb.AppendLine("⚡ Habilidades:");
                sb.AppendLine(HabilidadesEditor.Text);
                sb.AppendLine();
                sb.AppendLine($"Disponibilidad: {(DisponibilidadCheckBox.IsChecked ? "Inmediata" : DisponibilidadPicker.Date.ToShortDateString())}");
                sb.AppendLine($"Modalidad: {ModalidadPicker.SelectedItem}");
            sb.AppendLine();
            sb.AppendLine("¡Gracias por la oportunidad!");

            var message = new EmailMessage
            {
                Subject = $"Solicitud de Empleo: {NombreEntry.Text}",
                Body    = sb.ToString(),
                To      = new List<string> { "angeldavidg879@gmail.com" }
            };

                try
                {
                    var subject = Uri.EscapeDataString($"Solicitud de Empleo: {NombreEntry.Text}");
                    var body = Uri.EscapeDataString(sb.ToString());
                    var to = "angeldavidg879@gmail.com";

                    var mailtoUrl = $"mailto:{to}?subject={subject}&body={body}";

                    await Launcher.Default.OpenAsync(mailtoUrl);
                    await DisplayAlert("Listo", "Se abrió el navegador o la app de correo predeterminada.", "OK");
                }
                catch (Exception ex)
                {
                    await DisplayAlert("Error", $"No se pudo abrir el navegador o cliente de correo: {ex.Message}", "OK");
                }

                // ───────────────────────────────────
            }
        }
    finally
        {
            EnviarButton.Text = "📤 Enviar Solicitud";
            EnviarButton.IsEnabled = true;
        }
    }


    private async Task MostrarErrores(List<string> errores)
    {
        ResultadoTituloLabel.Text = "❌ Errores encontrados:";
        ResultadoLabel.Text = string.Join("\n", errores);
        ResultadoFrame.BackgroundColor = Color.FromArgb("#fef2f2");
        ResultadoFrame.BorderColor = Color.FromArgb("#ef4444");
        ResultadoTituloLabel.TextColor = Color.FromArgb("#b91c1c");
        ResultadoLabel.TextColor = Color.FromArgb("#b91c1c");
        ResultadoFrame.IsVisible = true;

        await Task.Delay(100);
        await ScrollToResultado();

        await DisplayAlert("❌ Formulario incompleto",
            $"Por favor corrija los siguientes errores:\n\n{string.Join("\n", errores.Take(3))}" +
            (errores.Count > 3 ? $"\n... y {errores.Count - 3} más." : ""),
            "Entendido");
    }

    private async Task ProcesarSolicitud()
    {
        var solicitud = CrearObjetoSolicitud();

        await Task.Delay(1500);

        ResultadoTituloLabel.Text = "✅ ¡Solicitud enviada exitosamente!";
        ResultadoLabel.Text = GenerarResumenSolicitud(solicitud);
        ResultadoFrame.BackgroundColor = Color.FromArgb("#f0fdf4");
        ResultadoFrame.BorderColor = Color.FromArgb("#10b981");
        ResultadoTituloLabel.TextColor = Color.FromArgb("#047857");
        ResultadoLabel.TextColor = Color.FromArgb("#065f46");
        ResultadoFrame.IsVisible = true;

        await Task.Delay(100);
        await ScrollToResultado();

        await DisplayAlert("🎉 ¡Éxito!",
            "Su solicitud de empleo ha sido enviada correctamente. Pronto nos pondremos en contacto con usted.",
            "Excelente");

        bool limpiar = await DisplayAlert("Limpiar formulario",
            "¿Desea limpiar el formulario para enviar otra solicitud?",
            "Sí",
            "No");

        if (limpiar)
        {
            await LimpiarFormulario();
        }
    }

    private SolicitudEmpleo CrearObjetoSolicitud()
    {
        var salarioLimpio = SalarioEntry.Text?.Replace("$", "").Replace(",", "") ?? "0";
        decimal.TryParse(salarioLimpio, out decimal salario);

        // Crear teléfono completo
        var ladaCompleta = LadaPicker.SelectedItem?.ToString() ?? "";
        var codigoLada = ladaCompleta.Split(' ')[0];
        var numeroLimpio = Regex.Replace(TelefonoEntry.Text ?? "", @"[^\d]", "");
        var telefonoCompleto = codigoLada + numeroLimpio;

        return new SolicitudEmpleo
        {
            NombreCompleto = NombreEntry.Text?.Trim(),
            Email = EmailEntry.Text?.Trim(),
            Telefono = telefonoCompleto,
            FechaNacimiento = FechaNacimientoPicker.Date,
            PuestoDeseado = PuestoEntry.Text?.Trim(),
            AreaTrabajo = AreaTrabajoPicker.SelectedItem?.ToString(),
            SalarioEsperado = salario,
            ExperienciaPrevia = ExperienciaEditor.Text?.Trim(),
            NivelEducacion = EducacionPicker.SelectedItem?.ToString(),
            InstitucionEducativa = InstitucionEntry.Text?.Trim(),
            CarreraEspecialidad = CarreraEntry.Text?.Trim(),
            HabilidadesTecnicas = HabilidadesEditor.Text?.Trim(),
            DisponibilidadInmediata = DisponibilidadCheckBox.IsChecked,
            FechaDisponibilidad = DisponibilidadPicker.Date,
            ModalidadTrabajo = ModalidadPicker.SelectedItem?.ToString(),
            ManejaIngles = InglesCheckBox.IsChecked,
            NivelIngles = NivelInglesPicker.SelectedItem?.ToString(),
            OtroIdioma = OtroIdiomaCheckBox.IsChecked ? OtroIdiomaEntry.Text?.Trim() : null,
            FechaEnvio = DateTime.Now
        };
    }

    private string GenerarResumenSolicitud(SolicitudEmpleo solicitud)
    {
        var edad = CalcularEdad(solicitud.FechaNacimiento);
        var disponibilidad = solicitud.DisponibilidadInmediata
            ? "Inmediata"
            : solicitud.FechaDisponibilidad.ToString("dd/MM/yyyy");

        var telefonoFormateado = FormatearTelefonoParaMostrar(solicitud.Telefono);

        return $"📋 Resumen de su solicitud:\n\n" +
               $"👤 Candidato: {solicitud.NombreCompleto}\n" +
               $"📧 Email: {solicitud.Email}\n" +
               $"📞 Teléfono: {telefonoFormateado}\n" +
               $"🎂 Edad: {edad} años\n" +
               $"💼 Puesto: {solicitud.PuestoDeseado}\n" +
               $"🏢 Área: {solicitud.AreaTrabajo}\n" +
               $"💰 Salario esperado: {solicitud.SalarioEsperado:$}\n" +
               $"🎓 Educación: {solicitud.NivelEducacion}\n" +
               $"🏠 Modalidad: {solicitud.ModalidadTrabajo}\n" +
               $"📅 Disponibilidad: {disponibilidad}\n" +
               $"🕐 Enviado: {solicitud.FechaEnvio:dd/MM/yyyy HH:mm}\n\n" +
               $"Gracias por su interés en unirse a nuestro equipo. " +
               $"Revisaremos su solicitud y nos pondremos en contacto pronto.";
    }

    private string FormatearTelefonoParaMostrar(string telefono)
    {
        if (string.IsNullOrEmpty(telefono) || telefono.Length != 10)
            return telefono;

        // Determinar la LADA basándose en los primeros dígitos
        if (telefono.StartsWith("55") || telefono.StartsWith("56"))
            return $"({telefono.Substring(0, 2)}) {telefono.Substring(2, 4)}-{telefono.Substring(6, 4)}";
        else if (telefono.StartsWith("33") || telefono.StartsWith("81"))
            return $"({telefono.Substring(0, 2)}) {telefono.Substring(2, 4)}-{telefono.Substring(6, 4)}";
        else if (telefono.StartsWith("656") || telefono.StartsWith("614") || telefono.StartsWith("999"))
            return $"({telefono.Substring(0, 3)}) {telefono.Substring(3, 3)}-{telefono.Substring(6, 4)}";
        else
            return $"({telefono.Substring(0, 3)}) {telefono.Substring(3, 3)}-{telefono.Substring(6, 4)}";
    }

    private async Task ScrollToResultado()
    {
        try
        {
            var scrollView = this.FindByName<ScrollView>("MainScrollView") ??
                            this.Content.FindByName<ScrollView>("MainScrollView");

            if (scrollView == null)
            {
                scrollView = FindScrollViewInHierarchy(this.Content);
            }

            if (scrollView != null)
            {
                await scrollView.ScrollToAsync(ResultadoFrame, ScrollToPosition.MakeVisible, true);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error al hacer scroll: {ex.Message}");
        }
    }

    private ScrollView FindScrollViewInHierarchy(IView view)
    {
        if (view is ScrollView scrollView)
            return scrollView;

        if (view is Layout layout)
        {
            foreach (var child in layout.Children)
            {
                var result = FindScrollViewInHierarchy(child);
                if (result != null)
                    return result;
            }
        }
        else if (view is ContentView contentView && contentView.Content != null)
        {
            return FindScrollViewInHierarchy(contentView.Content);
        }

        return null;
    }

    #endregion

    #region Métodos de Utilidad

    private int CalcularEdad(DateTime fechaNacimiento)
    {
        var edad = DateTime.Now.Year - fechaNacimiento.Year;
        if (DateTime.Now.DayOfYear < fechaNacimiento.DayOfYear)
            edad--;
        return edad;
    }

    #endregion
}

#region Clases de Apoyo

public class SolicitudEmpleo
{
    public string NombreCompleto { get; set; }
    public string Email { get; set; }
    public string Telefono { get; set; }
    public DateTime FechaNacimiento { get; set; }
    public string PuestoDeseado { get; set; }
    public string AreaTrabajo { get; set; }
    public decimal SalarioEsperado { get; set; }
    public string ExperienciaPrevia { get; set; }
    public string NivelEducacion { get; set; }
    public string InstitucionEducativa { get; set; }
    public string CarreraEspecialidad { get; set; }
    public string HabilidadesTecnicas { get; set; }
    public bool DisponibilidadInmediata { get; set; }
    public DateTime FechaDisponibilidad { get; set; }
    public string ModalidadTrabajo { get; set; }
    public bool ManejaIngles { get; set; }
    public string NivelIngles { get; set; }
    public string OtroIdioma { get; set; }
    public DateTime FechaEnvio { get; set; }

    public int Edad => DateTime.Now.Year - FechaNacimiento.Year -
                      (DateTime.Now.DayOfYear < FechaNacimiento.DayOfYear ? 1 : 0);

    public override string ToString()
    {
        return $"{NombreCompleto} - {PuestoDeseado} - {SalarioEsperado:$}";
    }
}

public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new List<string>();

    public string ErrorsAsString => string.Join("\n", Errors);
    public int ErrorCount => Errors.Count;
}

#endregion