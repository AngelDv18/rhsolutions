using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.IO;
using System.Net.Http.Headers;
using MauiColor = Microsoft.Maui.Graphics.Color;


namespace rhsolutions;

public partial class ContratoEmpleadoPage : ContentPage
{
    private readonly Dictionary<string, string> _errores = new();
    private bool _mostrandoVistaPrevia = false;
    private readonly HttpClient _httpClient;

    public ContratoEmpleadoPage()
    {
        InitializeComponent();
        _httpClient = new HttpClient(); // NUEVA LÍNEA
        ConfigurarEventos();
        ConfigurarFechaInicial();
        ConfigurarPlaceholdersPersonalizados();
    }

    private void ConfigurarEventos()
    {
        // Eventos de validación en tiempo real
        EmpleadoNombreEntry.TextChanged += ValidarNombreEmpleado;
        CurpEntry.TextChanged += ValidarCurp;
        TelefonoEmpleadoEntry.TextChanged += ValidarTelefono;
        EmailEmpleadoEntry.TextChanged += ValidarEmail;
        SalarioEntry.TextChanged += ValidarSalario;
        PuestoEntry.TextChanged += ValidarPuesto;

        // Eventos de botones (se asignarán via código ya que no están en el XAML)
        AsignarEventosBotones();
    }

    private void AsignarEventosBotones()
    {
        // Buscar botones por texto ya que no tienen x:Name
        var stackLayout = (StackLayout)((ScrollView)Content).Content;
        var botonesContainer = stackLayout.Children.OfType<StackLayout>()
            .FirstOrDefault(s => s.Orientation == StackOrientation.Horizontal);

        if (botonesContainer != null)
        {
            var botones = botonesContainer.Children.OfType<Button>().ToList();
            if (botones.Count >= 3)
            {
                botones[0].Clicked += LimpiarFormulario; // Limpiar
                botones[1].Clicked += MostrarVistaPrevia; // Vista Previa
                botones[2].Clicked += GenerarContrato; // Generar Contrato
            }
        }

        // Botón de descarga PDF
        var contratoFrame = stackLayout.Children.OfType<Frame>()
            .FirstOrDefault(f => f.StyleId == "ContratoFrame" || !f.IsVisible);

        if (contratoFrame != null)
        {
            var botonPdf = ((StackLayout)contratoFrame.Content).Children.OfType<Button>().FirstOrDefault();
            if (botonPdf != null)
            {
                botonPdf.Clicked += DescargarPdf;
            }
        }
    }

    private void ConfigurarFechaInicial()
    {
        FechaInicioDatePicker.Date = DateTime.Today.AddDays(7);
        FechaInicioDatePicker.MinimumDate = DateTime.Today;
        FechaInicioDatePicker.MaximumDate = DateTime.Today.AddYears(1);
    }

    private void ConfigurarPlaceholdersPersonalizados()
    {
        // Configurar formato de entrada para teléfono
        TelefonoEmpleadoEntry.Behaviors.Add(new TelefonoFormatBehavior());

        // Configurar formato de entrada para salario
        SalarioEntry.Behaviors.Add(new MonedaFormatBehavior());
    }

    #region Validaciones en Tiempo Real

    private async void ValidarNombreEmpleado(object sender, TextChangedEventArgs e)
    {
        var entry = (Entry)sender;
        var nombre = e.NewTextValue?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(nombre))
        {
            _errores["nombre"] = "El nombre es obligatorio";
            await MostrarErrorEnCampo(entry, "Nombre requerido");
        }
        else if (nombre.Length < 3)
        {
            _errores["nombre"] = "El nombre debe tener al menos 3 caracteres";
            await MostrarErrorEnCampo(entry, "Muy corto");
        }
        else if (!Regex.IsMatch(nombre, @"^[a-zA-ZáéíóúÁÉÍÓÚñÑ\s]+$"))
        {
            _errores["nombre"] = "Solo se permiten letras y espacios";
            await MostrarErrorEnCampo(entry, "Solo letras");
        }
        else
        {
            _errores.Remove("nombre");
            await LimpiarErrorEnCampo(entry);
        }
    }

    private async void ValidarCurp(object sender, TextChangedEventArgs e)
    {
        var entry = (Entry)sender;
        var curp = e.NewTextValue?.Trim().ToUpper() ?? "";

        if (string.IsNullOrWhiteSpace(curp))
        {
            _errores["curp"] = "CURP/RFC es obligatorio";
            await MostrarErrorEnCampo(entry, "CURP/RFC requerido");
        }
        else if (curp.Length == 18 && !ValidarFormatoCurp(curp))
        {
            _errores["curp"] = "Formato de CURP inválido";
            await MostrarErrorEnCampo(entry, "CURP inválida");
        }
        else if (curp.Length == 13 && !ValidarFormatoRfc(curp))
        {
            _errores["curp"] = "Formato de RFC inválido";
            await MostrarErrorEnCampo(entry, "RFC inválido");
        }
        else if (curp.Length != 13 && curp.Length != 18 && curp.Length > 0)
        {
            _errores["curp"] = "Debe ser CURP (18 dígitos) o RFC (13 dígitos)";
            await MostrarErrorEnCampo(entry, "Longitud incorrecta");
        }
        else
        {
            _errores.Remove("curp");
            await LimpiarErrorEnCampo(entry);
            // Actualizar el texto con formato correcto
            if (entry.Text != curp)
                entry.Text = curp;
        }
    }

    private async void ValidarTelefono(object sender, TextChangedEventArgs e)
    {
        var entry = (Entry)sender;
        var telefono = e.NewTextValue?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(telefono))
        {
            _errores["telefono"] = "El teléfono es obligatorio";
            await MostrarErrorEnCampo(entry, "Teléfono requerido");
        }
        else if (!Regex.IsMatch(telefono.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", ""), @"^\d{10}$"))
        {
            _errores["telefono"] = "Debe contener exactamente 10 dígitos";
            await MostrarErrorEnCampo(entry, "10 dígitos requeridos");
        }
        else
        {
            _errores.Remove("telefono");
            await LimpiarErrorEnCampo(entry);
        }
    }

    private async void ValidarEmail(object sender, TextChangedEventArgs e)
    {
        var entry = (Entry)sender;
        var email = e.NewTextValue?.Trim().ToLower() ?? string.Empty;

        // Dominios permitidos
        var dominiosValidos = new[] { "gmail.com", "hotmail.com", "outlook.com", "yahoo.com", "live.com" };

        if (string.IsNullOrWhiteSpace(email))
        {
            _errores["email"] = "El email es obligatorio";
            await MostrarErrorEnCampo(entry, "Email requerido");
            return;
        }

        // Validar formato general
        var match = Regex.Match(email,
            @"^(?<usuario>[a-zA-Z0-9._%+-]+)@(?<dominio>[a-zA-Z0-9.-]+\.[a-zA-Z]{2,})$");
        if (!match.Success)
        {
            _errores["email"] = "Formato de email inválido";
            await MostrarErrorEnCampo(entry, "Email inválido");
            return;
        }

        // Validar dominio específico
        var dominio = match.Groups["dominio"].Value;
        if (!dominiosValidos.Contains(dominio))
        {
            _errores["email"] = $"Solo se permiten correos de: {string.Join(", ", dominiosValidos)}";
            await MostrarErrorEnCampo(entry, "Dominio no permitido");
        }
        else
        {
            _errores.Remove("email");
            await LimpiarErrorEnCampo(entry);
        }
    }


    // También actualiza el método ValidarSalario para manejar mejor la validación
    private async void ValidarSalario(object sender, TextChangedEventArgs e)
    {
        var entry = (Entry)sender;
        var salarioText = e.NewTextValue?.Replace("$", "").Replace(",", "").Trim() ?? "";

        if (string.IsNullOrWhiteSpace(salarioText))
        {
            _errores["salario"] = "El salario es obligatorio";
            await MostrarErrorEnCampo(entry, "Salario requerido");
            return;
        }

        // Validar que sea un número válido
        if (!decimal.TryParse(salarioText, out decimal salario))
        {
            _errores["salario"] = "Debe ser un número válido";
            await MostrarErrorEnCampo(entry, "Número inválido");
            return;
        }

        // Validar que sea positivo
        if (salario <= 0)
        {
            _errores["salario"] = "El salario debe ser mayor a 0";
            await MostrarErrorEnCampo(entry, "Debe ser mayor a 0");
            return;
        }

        // Validar salario mínimo (opcional, puedes ajustar este valor)
        if (salario <= 1000)
        {
            _errores["salario"] = "Salario por debajo del mínimo legal";
            await MostrarErrorEnCampo(entry, "Muy bajo");
            return;
        }

        // Validar que no sea excesivamente alto (evitar errores de entrada)
        if (salario >= 9999999)
        {
            _errores["salario"] = "El salario ingresado es demasiado alto";
            await MostrarErrorEnCampo(entry, "Valor muy alto");
            return;
        }

        // Si llegamos aquí, el salario es válido
        _errores.Remove("salario");
        await LimpiarErrorEnCampo(entry);
    }

    private async void ValidarPuesto(object sender, TextChangedEventArgs e)
    {
        var entry = (Entry)sender;
        var puesto = e.NewTextValue?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(puesto))
        {
            _errores["puesto"] = "El puesto es obligatorio";
            await MostrarErrorEnCampo(entry, "Puesto requerido");
        }
        else if (puesto.Length < 3)
        {
            _errores["puesto"] = "El puesto debe tener al menos 3 caracteres";
            await MostrarErrorEnCampo(entry, "Muy corto");
        }
        else
        {
            _errores.Remove("puesto");
            await LimpiarErrorEnCampo(entry);
        }
    }

    #endregion

    #region Validaciones de Formato

    private bool ValidarFormatoCurp(string curp)
    {
        // Patrón básico de CURP: 4 letras, 6 números, 1 letra, 1 número, 1 letra, 5 caracteres alfanuméricos
        var patron = @"^[A-Z]{4}\d{6}[HM][A-Z]{5}[0-9A-Z]\d$";
        return Regex.IsMatch(curp, patron);
    }

    private bool ValidarFormatoRfc(string rfc)
    {
        // Patrón básico de RFC: 4 letras, 6 números, 3 caracteres alfanuméricos
        var patron = @"^[A-Z]{4}\d{6}[0-9A-Z]{3}$";
        return Regex.IsMatch(rfc, patron);
    }

    #endregion

    #region Eventos de Botones

    private async void LimpiarFormulario(object sender, EventArgs e)
    {
        bool confirmar = await DisplayAlert("Confirmar",
            "¿Está seguro de que desea limpiar todos los campos?",
            "Sí", "No");

        if (!confirmar) return;

        // Limpiar campos del empleado
        EmpleadoNombreEntry.Text = "";
        CurpEntry.Text = "";
        DireccionEditor.Text = "";
        TelefonoEmpleadoEntry.Text = "";
        EmailEmpleadoEntry.Text = "";

        // Limpiar campos del puesto
        PuestoEntry.Text = "";
        DepartamentoPicker.SelectedIndex = -1;
        SalarioEntry.Text = "";
        TipoContratoPicker.SelectedIndex = -1;
        HoraInicioTimePicker.Time = new TimeSpan(9, 0, 0);
        HoraFinTimePicker.Time = new TimeSpan(18, 0, 0);
        FechaInicioDatePicker.Date = DateTime.Today.AddDays(7);

        // Limpiar campos de empresa (mantener valores por defecto)
        // No limpiamos estos campos ya que son datos de la empresa

        // Limpiar cláusulas
        PeriodoPruebaCheckBox.IsChecked = false;
        SeguroMedicoCheckBox.IsChecked = true;
        ValesDespensaCheckBox.IsChecked = false;
        BonoProductividadCheckBox.IsChecked = false;
        ObservacionesEditor.Text = "";

        // Ocultar vista previa
        ContratoFrame.IsVisible = false;
        _mostrandoVistaPrevia = false;

        // Limpiar errores
        _errores.Clear();

        await DisplayAlert("Éxito", "Formulario limpiado correctamente", "OK");
    }

    // También actualiza estos métodos para manejar mejor los errores

    private async void MostrarVistaPrevia(object sender, EventArgs e)
    {
        try
        {
            if (!await ValidarFormularioCompleto())
                return;

            var contratoTexto = GenerarTextoContrato();

            // Validar que ContratoLabel no sea null
            if (ContratoLabel == null)
            {
                await DisplayAlert("Error", "Error interno: ContratoLabel no está inicializado", "OK");
                return;
            }

            // Validar que ContratoFrame no sea null
            if (ContratoFrame == null)
            {
                await DisplayAlert("Error", "Error interno: ContratoFrame no está inicializado", "OK");
                return;
            }

            ContratoLabel.Text = contratoTexto;
            ContratoFrame.IsVisible = true;
            _mostrandoVistaPrevia = true;

            // Hacer scroll hacia la vista previa
            await Task.Delay(100);

            var scrollView = Content as ScrollView;
            if (scrollView != null)
            {
                await scrollView.ScrollToAsync(ContratoFrame, ScrollToPosition.Start, true);
            }

            await DisplayAlert("Vista Previa", "Contrato generado. Revise la información antes de generar el documento final.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Error al generar vista previa: {ex.Message}", "OK");
            System.Diagnostics.Debug.WriteLine($"Error en MostrarVistaPrevia: {ex.Message}");
        }
    }


    private async void GenerarContrato(object sender, EventArgs e)
    {
        try
        {
            if (!await ValidarFormularioCompleto())
                return;

            var contratoTexto = GenerarTextoContrato();

            // Validar elementos UI
            if (ContratoLabel == null || ContratoFrame == null)
            {
                await DisplayAlert("Error", "Error interno: Elementos de UI no inicializados", "OK");
                return;
            }

            // Mostrar contrato si no está visible
            if (!_mostrandoVistaPrevia)
            {
                ContratoLabel.Text = contratoTexto;
                ContratoFrame.IsVisible = true;
            }

            await DisplayAlert("Contrato Generado",
                "El contrato ha sido generado exitosamente. Use el botón 'Descargar PDF' para obtener el documento.",
                "OK");

            // Hacer scroll hacia el contrato
            await Task.Delay(100);

            var scrollView = Content as ScrollView;
            if (scrollView != null)
            {
                await scrollView.ScrollToAsync(ContratoFrame, ScrollToPosition.Start, true);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Error al generar contrato: {ex.Message}", "OK");
            System.Diagnostics.Debug.WriteLine($"Error en GenerarContrato: {ex.Message}");
        }
    }

    // Método para generar PDF a partir de texto plano
    private byte[] GenerarPDFFromText(string textoContrato)
    {
        // Crear y configurar el documento
        var pdf = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(12));

                page.Content().Column(column =>
                {
                    // Título
                    column.Item().Text("Contrato Individual de Trabajo").Bold().FontSize(14).AlignCenter();
                    column.Item().LineHorizontal(1);
                    column.Item().PaddingVertical(5);

                    // Texto del contrato línea por línea
                    using var reader = new StringReader(textoContrato);
                    string linea;
                    while ((linea = reader.ReadLine()) != null)
                    {
                        column.Item().Text(linea).LineHeight(1.2f);
                    }
                });
            });
        });

        // Generar PDF y devolver bytes
        return pdf.GeneratePdf();
    }

    // Botón Descargar PDF: genera y guarda localmente
    private async void DescargarPdf(object sender, EventArgs e)
    {
        try
        {
            if (!await ValidarFormularioCompleto()) return;

            // 1. Generar el contenido del contrato
            var textoContrato = GenerarTextoContrato();
            var pdfBytes = GenerarPDFFromText(textoContrato);

            // 2. Generar nombre y ruta temporal del archivo
            var nombreArchivo = $"Contrato_{EmpleadoNombreEntry.Text.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd}.pdf";
            var rutaArchivo = Path.Combine(FileSystem.CacheDirectory, nombreArchivo);

            // 3. Guardar el archivo localmente (en caché temporal)
            await File.WriteAllBytesAsync(rutaArchivo, pdfBytes);

            // 4. Compartir el archivo con el diálogo nativo del sistema
            await Share.RequestAsync(new ShareFileRequest
            {
                Title = "Compartir contrato PDF",
                File = new ShareFile(rutaArchivo)
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo generar ni compartir el PDF: {ex.Message}", "OK");
            System.Diagnostics.Debug.WriteLine($"Error en DescargarPdf: {ex.Message}");
        }
    }







    #endregion

    #region Validación del Formulario

    private async Task<bool> ValidarFormularioCompleto()
    {
        var erroresValidacion = new List<string>();

        // Validar campos obligatorios
        if (string.IsNullOrWhiteSpace(EmpleadoNombreEntry.Text))
            erroresValidacion.Add("• Nombre del empleado es obligatorio");

        if (string.IsNullOrWhiteSpace(CurpEntry.Text))
            erroresValidacion.Add("• CURP/RFC es obligatorio");

        if (string.IsNullOrWhiteSpace(DireccionEditor.Text))
            erroresValidacion.Add("• Dirección es obligatoria");

        if (string.IsNullOrWhiteSpace(TelefonoEmpleadoEntry.Text))
            erroresValidacion.Add("• Teléfono es obligatorio");

        if (string.IsNullOrWhiteSpace(EmailEmpleadoEntry.Text))
            erroresValidacion.Add("• Email es obligatorio");

        if (string.IsNullOrWhiteSpace(PuestoEntry.Text))
            erroresValidacion.Add("• Puesto es obligatorio");

        if (DepartamentoPicker.SelectedIndex == -1)
            erroresValidacion.Add("• Debe seleccionar un departamento");

        if (string.IsNullOrWhiteSpace(SalarioEntry.Text))
            erroresValidacion.Add("• Salario es obligatorio");

        if (TipoContratoPicker.SelectedIndex == -1)
            erroresValidacion.Add("• Debe seleccionar tipo de contrato");

        // Validar que no haya errores de formato
        if (_errores.Any())
        {
            erroresValidacion.Add("• Corrija los errores de formato marcados en rojo");
        }

        // Validar horarios
        if (HoraFinTimePicker.Time <= HoraInicioTimePicker.Time)
        {
            erroresValidacion.Add("• La hora de fin debe ser posterior a la hora de inicio");
        }

        // Validar fecha de inicio
        if (FechaInicioDatePicker.Date < DateTime.Today)
        {
            erroresValidacion.Add("• La fecha de inicio no puede ser anterior a hoy");
        }

        if (erroresValidacion.Any())
        {
            var mensaje = "Por favor corrija los siguientes errores:\n\n" + string.Join("\n", erroresValidacion);
            await DisplayAlert("Errores de Validación", mensaje, "OK");
            return false;
        }

        return true;
    }

    #endregion

    #region Generación del Contrato

    private string GenerarTextoContrato()
    {
        try
        {
            var sb = new StringBuilder();
            var fechaActual = DateTime.Now.ToString("dd 'de' MMMM 'de' yyyy", new System.Globalization.CultureInfo("es-MX"));
            var fechaInicio = FechaInicioDatePicker.Date.ToString("dd 'de' MMMM 'de' yyyy", new System.Globalization.CultureInfo("es-MX"));

            sb.AppendLine("CONTRATO INDIVIDUAL DE TRABAJO");
            sb.AppendLine(new string('=', 50));
            sb.AppendLine();

            sb.AppendLine($"En la Ciudad de México, a {fechaActual}, se celebra el presente Contrato Individual de Trabajo, de conformidad con lo dispuesto en la Ley Federal del Trabajo, entre las siguientes partes:");
            sb.AppendLine();

            // Información de la empresa - Con validaciones null
            sb.AppendLine("EL PATRÓN:");
            sb.AppendLine($"Razón Social: {RazonSocialEntry?.Text ?? "No especificado"}");
            sb.AppendLine($"RFC: {RfcEmpresaEntry?.Text ?? "No especificado"}");
            sb.AppendLine($"Domicilio: {DomicilioEmpresaEditor?.Text ?? "No especificado"}");
            sb.AppendLine($"Representado por: {RepresentanteLegalEntry?.Text ?? "No especificado"}");
            sb.AppendLine();

            // Información del empleado - Con validaciones null
            sb.AppendLine("EL TRABAJADOR:");
            sb.AppendLine($"Nombre: {EmpleadoNombreEntry?.Text ?? "No especificado"}");
            sb.AppendLine($"CURP/RFC: {CurpEntry?.Text ?? "No especificado"}");
            sb.AppendLine($"Domicilio: {DireccionEditor?.Text ?? "No especificado"}");
            sb.AppendLine($"Teléfono: {TelefonoEmpleadoEntry?.Text ?? "No especificado"}");
            sb.AppendLine($"Email: {EmailEmpleadoEntry?.Text ?? "No especificado"}");
            sb.AppendLine();

            // Cláusulas del contrato
            sb.AppendLine("CLÁUSULAS:");
            sb.AppendLine();

            sb.AppendLine("PRIMERA.- PUESTO Y FUNCIONES");

            // Validación segura para Picker
            string departamento = "No especificado";
            if (DepartamentoPicker?.ItemsSource != null &&
                DepartamentoPicker.SelectedIndex >= 0 &&
                DepartamentoPicker.SelectedIndex < DepartamentoPicker.ItemsSource.Count)
            {
                var itemsSource = DepartamentoPicker.ItemsSource as IList<string>;
                if (itemsSource != null)
                {
                    departamento = itemsSource[DepartamentoPicker.SelectedIndex];
                }
            }

            sb.AppendLine($"El trabajador prestará sus servicios como {PuestoEntry?.Text ?? "No especificado"} en el departamento de {departamento}, desempeñando las funciones inherentes a dicho puesto y aquellas que le sean asignadas por su superior jerárquico, siempre que sean compatibles con su categoría y especialidad profesional.");
            sb.AppendLine();

            sb.AppendLine("SEGUNDA.- TIPO DE CONTRATO Y VIGENCIA");

            // Validación segura para TipoContrato
            string tipoContrato = "tiempo indeterminado";
            if (TipoContratoPicker?.ItemsSource != null &&
                TipoContratoPicker.SelectedIndex >= 0 &&
                TipoContratoPicker.SelectedIndex < TipoContratoPicker.ItemsSource.Count)
            {
                var itemsSource = TipoContratoPicker.ItemsSource as IList<string>;
                if (itemsSource != null)
                {
                    tipoContrato = itemsSource[TipoContratoPicker.SelectedIndex].ToLower();
                }
            }

            sb.AppendLine($"El presente contrato es por {tipoContrato}, iniciando sus efectos el día {fechaInicio}.");

            if (PeriodoPruebaCheckBox?.IsChecked == true)
            {
                sb.AppendLine("Se establece un período de prueba de 30 días naturales, durante el cual cualquiera de las partes podrá dar por terminada la relación laboral sin responsabilidad.");
            }
            sb.AppendLine();

            sb.AppendLine("TERCERA.- JORNADA DE TRABAJO");

            // Validación segura para TimePickers
            var horaInicio = HoraInicioTimePicker?.Time ?? new TimeSpan(9, 0, 0);
            var horaFin = HoraFinTimePicker?.Time ?? new TimeSpan(17, 0, 0);

            sb.AppendLine($"La jornada de trabajo será de {horaInicio:hh\\:mm} a {horaFin:hh\\:mm} horas, de lunes a viernes. El trabajador tendrá derecho a un período de descanso de una hora para tomar sus alimentos.");
            sb.AppendLine();

            sb.AppendLine("CUARTA.- SALARIO");

            // Validación segura para Salario
            decimal salario = 0;
            string salarioTexto = SalarioEntry?.Text?.Replace("$", "").Replace(",", "") ?? "0";

            if (!decimal.TryParse(salarioTexto, out salario))
            {
                salario = 0;
            }

            sb.AppendLine($"El trabajador percibirá un salario mensual de ${salario:N2} (pesos), que será cubierto en forma quincenal. Dicho salario se encuentra integrado y será gravable conforme a las disposiciones fiscales aplicables.");
            sb.AppendLine();

            sb.AppendLine("QUINTA.- PRESTACIONES");
            sb.AppendLine("Además del salario estipulado, el trabajador tendrá derecho a las siguientes prestaciones:");
            sb.AppendLine("• Vacaciones conforme a la Ley Federal del Trabajo");
            sb.AppendLine("• Aguinaldo equivalente a 15 días de salario");
            sb.AppendLine("• Prima vacacional del 25%");

            if (SeguroMedicoCheckBox?.IsChecked == true)
                sb.AppendLine("• Seguro médico empresarial");

            if (ValesDespensaCheckBox?.IsChecked == true)
                sb.AppendLine("• Vales de despensa");

            if (BonoProductividadCheckBox?.IsChecked == true)
                sb.AppendLine("• Bono por productividad según políticas de la empresa");

            sb.AppendLine("• Inscripción al Instituto Mexicano del Seguro Social");
            sb.AppendLine("• Aportaciones al INFONAVIT y SAR");
            sb.AppendLine();

            sb.AppendLine("SEXTA.- OBLIGACIONES DEL TRABAJADOR");
            sb.AppendLine("El trabajador se obliga a:");
            sb.AppendLine("• Cumplir con puntualidad y eficiencia las labores encomendadas");
            sb.AppendLine("• Observar buenas costumbres durante el trabajo");
            sb.AppendLine("• Guardar absoluta reserva sobre los asuntos que llegue a conocer");
            sb.AppendLine("• Cumplir con el reglamento interior de trabajo");
            sb.AppendLine("• Someterse a los reconocimientos médicos que requiera la empresa");
            sb.AppendLine();

            sb.AppendLine("SÉPTIMA.- TERMINACIÓN");
            sb.AppendLine("El presente contrato podrá darse por terminado por cualquiera de las causas establecidas en los artículos 46, 47 y 51 de la Ley Federal del Trabajo.");
            sb.AppendLine();

            // Validación segura para Observaciones
            string observaciones = ObservacionesEditor?.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(observaciones))
            {
                sb.AppendLine("OCTAVA.- DISPOSICIONES ESPECIALES");
                sb.AppendLine(observaciones);
                sb.AppendLine();
            }

            sb.AppendLine("NOVENA.- LEGISLACIÓN APLICABLE");
            sb.AppendLine("Para todo lo no previsto en este contrato, se estará a lo dispuesto por la Ley Federal del Trabajo y demás disposiciones aplicables.");
            sb.AppendLine();

            sb.AppendLine("Leído que fue el presente contrato por las partes y enteradas de su contenido y alcance legal, lo firman por duplicado en el lugar y fecha señalados en el encabezado.");
            sb.AppendLine();
            sb.AppendLine();

            // Después de todo el cuerpo del contrato...
            sb.AppendLine();                     // un salto antes de “EL PATRÓN / EL TRABAJADOR”
            sb.AppendLine("EL PATRÓN".PadRight(66) + "EL TRABAJADOR");
            sb.AppendLine();                     // línea en blanco
            sb.AppendLine();                     // otra línea en blanco
            sb.AppendLine();                     // ¡una más!
                                                 // Líneas de firma separadas más horizontalmente
            var lineaPatron = new string('_', 25).PadRight(57);            // 25 guiones, luego 60 columnas de espacio
            var lineaEmpleado = new string('_', 25);                       // 25 guiones para empleado
            sb.AppendLine(lineaPatron + lineaEmpleado);
            sb.AppendLine();                     // espacio entre línea y nombre
            sb.AppendLine();                     // espacio extra
                                                 // Ahora los nombres justo debajo
            string representanteLegal = RepresentanteLegalEntry?.Text ?? "Representante Legal";
            string nombreEmpleado = EmpleadoNombreEntry?.Text ?? "Nombre del Empleado";
            sb.AppendLine(representanteLegal.PadRight(55) + nombreEmpleado);


            return sb.ToString();
        }
        catch (Exception ex)
        {
            // Log del error para debugging
            System.Diagnostics.Debug.WriteLine($"Error en GenerarTextoContrato: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");

            return $"Error al generar el contrato: {ex.Message}";
        }
    }

    #endregion

    #region Métodos de UI Helper

    private async Task MostrarErrorEnCampo(Entry entry, string mensaje)
    {
        var frame = (Frame)entry.Parent;
        frame.BorderColor = MauiColor.FromArgb("#ef4444");
        entry.PlaceholderColor = MauiColor.FromArgb("#ef4444");

        // Mostrar tooltip de error
        await frame.ScaleTo(1.05, 100);
        await frame.ScaleTo(1.0, 100);
    }

    private async Task LimpiarErrorEnCampo(Entry entry)
    {
        var frame = (Frame)entry.Parent;
        frame.BorderColor = MauiColor.FromArgb("#14b8a6");
        entry.PlaceholderColor = MauiColor.FromArgb("#9ca3af");

        await frame.ScaleTo(1.02, 50);
        await frame.ScaleTo(1.0, 50);
    }

    #endregion
}

#region Behaviors para Formato de Entrada

public class TelefonoFormatBehavior : Behavior<Entry>
{
    protected override void OnAttachedTo(Entry entry)
    {
        entry.TextChanged += OnTextChanged;
        base.OnAttachedTo(entry);
    }

    protected override void OnDetachingFrom(Entry entry)
    {
        entry.TextChanged -= OnTextChanged;
        base.OnDetachingFrom(entry);
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        var entry = (Entry)sender;
        var text = e.NewTextValue;

        if (string.IsNullOrEmpty(text)) return;

        // Remover todo excepto dígitos
        var digits = new string(text.Where(char.IsDigit).ToArray());

        if (digits.Length <= 10)
        {
            // Formatear como (555) 123-4567
            var formatted = digits.Length switch
            {
                <= 3 => digits,
                <= 6 => $"({digits.Substring(0, 3)}) {digits.Substring(3)}",
                <= 10 => $"({digits.Substring(0, 3)}) {digits.Substring(3, 3)}-{digits.Substring(6)}",
                _ => $"({digits.Substring(0, 3)}) {digits.Substring(3, 3)}-{digits.Substring(6, 4)}"
            };

            if (entry.Text != formatted)
            {
                entry.TextChanged -= OnTextChanged;
                entry.Text = formatted;
                entry.TextChanged += OnTextChanged;
            }
        }
    }
}

public class MonedaFormatBehavior : Behavior<Entry>
{
    private bool _isFormatting = false;

    protected override void OnAttachedTo(Entry entry)
    {
        entry.TextChanged += OnTextChanged;
        entry.Focused += OnFocused;
        entry.Unfocused += OnUnfocused;
        base.OnAttachedTo(entry);
    }

    protected override void OnDetachingFrom(Entry entry)
    {
        entry.TextChanged -= OnTextChanged;
        entry.Focused -= OnFocused;
        entry.Unfocused -= OnUnfocused;
        base.OnDetachingFrom(entry);
    }

    private void OnFocused(object sender, FocusEventArgs e)
    {
        var entry = (Entry)sender;
        if (!string.IsNullOrEmpty(entry.Text))
        {
            // Quitar formato al enfocar para facilitar edición
            var cleanText = entry.Text.Replace("$", "").Replace(",", "").Trim();
            if (decimal.TryParse(cleanText, out decimal value) && value > 0)
            {
                _isFormatting = true;
                entry.Text = value.ToString("0.00");
                _isFormatting = false;

                // Colocar cursor al final
                Device.BeginInvokeOnMainThread(() =>
                {
                    entry.CursorPosition = entry.Text.Length;
                });
            }
        }
    }

    private void OnUnfocused(object sender, FocusEventArgs e)
    {
        var entry = (Entry)sender;
        FormatCurrency(entry);
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isFormatting) return;

        var entry = (Entry)sender;
        var newText = e.NewTextValue ?? "";

        // Si el campo está vacío, no hacer nada
        if (string.IsNullOrWhiteSpace(newText))
        {
            return;
        }

        // Si el usuario está escribiendo y el campo tiene foco, no formatear hasta que pierda el foco
        if (entry.IsFocused)
        {
            // Solo permitir números y un punto decimal
            var cleanText = System.Text.RegularExpressions.Regex.Replace(newText, @"[^\d.]", "");

            // Asegurar solo un punto decimal
            var dotCount = cleanText.Count(c => c == '.');
            if (dotCount > 1)
            {
                var firstDotIndex = cleanText.IndexOf('.');
                cleanText = cleanText.Substring(0, firstDotIndex + 1) +
                           cleanText.Substring(firstDotIndex + 1).Replace(".", "");
            }

            // Limitar a 2 decimales
            var dotIndex = cleanText.IndexOf('.');
            if (dotIndex >= 0 && cleanText.Length > dotIndex + 3)
            {
                cleanText = cleanText.Substring(0, dotIndex + 3);
            }

            // Actualizar solo si es diferente
            if (entry.Text != cleanText)
            {
                _isFormatting = true;
                entry.Text = cleanText;
                _isFormatting = false;
            }
        }
    }

    private void FormatCurrency(Entry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Text)) return;

        var cleanText = entry.Text.Replace("$", "").Replace(",", "").Trim();

        if (decimal.TryParse(cleanText, out decimal value))
        {
            _isFormatting = true;
            entry.Text = $"${value:N2}";
            _isFormatting = false;
        }
    }
}

#endregion