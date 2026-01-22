using System;
using System.Drawing;
using System.Windows.Forms;
using System.Data;
using System.Text;
using MySql.Data.MySqlClient;
using System.Security.Cryptography;
using System.Runtime.InteropServices;

namespace Login1
{
    public partial class Form2 : Form
    {
        // --- CÓDIGO PARA MOVER LA VENTANA SIN BORDES ---
        [DllImport("user32.DLL", EntryPoint = "ReleaseCapture")]
        private extern static void ReleaseCapture();
        [DllImport("user32.DLL", EntryPoint = "SendMessage")]
        private extern static void SendMessage(System.IntPtr hWnd, int wMsg, int wParam, int lParam);

        private void panelSuperior_MouseDown(object sender, MouseEventArgs e)
        {
            ReleaseCapture();
            SendMessage(this.Handle, 0x112, 0xf012, 0);
        }

        // Variables de estado
        private bool esCierreDeSesion = false;
        private string usuarioOriginalParaEditar = null;
        private string usuarioLogueado;
        private string rolLogueado;

        // Controles Dinámicos del Panel Admin
        private Panel panelAdmin;
        private DataGridView tablaUsuarios;
        private Button btnEliminarAccion, btnGuardarAccion, btnEditarAccion;
        private TextBox txtNuevoUser, txtNuevoPass, txtEmail, txtBuscar;
        private ComboBox comboRol, comboEstado;

        // --- CONSTRUCTORES ---
        public Form2()
        {
            InitializeComponent();
            ConfigurarEventosExtra();
            ConfigurarEntornoTotal("ADMIN", "Admin");
            CargarDatos();
        }

        public Form2(string usuario, string rol)
        {
            InitializeComponent();
            this.usuarioLogueado = usuario;
            this.rolLogueado = rol;
            ConfigurarEventosExtra();
            ConfigurarEntornoTotal(usuario, rol);
            CargarDatos();
        }

        // --- CONFIGURACIÓN DE EVENTOS ---
        private void ConfigurarEventosExtra()
        {
            // Movimiento de ventana al arrastrar el panel superior
            this.panelSuperior.MouseDown += new MouseEventHandler(panelSuperior_MouseDown);

            // Conectar el botón de salida (X)
            this.btnSalir.Click += new EventHandler(btnSalir_Click);

            // CONECTAR BOTÓN MINIMIZAR (Crucial para que funcione)
            if (this.btnMinimizar != null)
            {
                this.btnMinimizar.Click += new EventHandler(btnMinimizar_Click);
            }

            // Asegurar que el formulario maneje bien el cierre
            this.FormClosing += new FormClosingEventHandler(Form2_FormClosing);
        }

        private void btnMinimizar_Click(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Minimized;
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnCerrarSesion_Click(object sender, EventArgs e)
        {
            esCierreDeSesion = true;
            this.Close();
        }

        private void Form2_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (esCierreDeSesion)
            {
                Form1 login = new Form1();
                login.Show();
            }
            else
            {
                Application.Exit();
            }
        }

        // --- GESTIÓN DE LOGS (Extensión Sugerida) ---
        private void RegistrarLog(string accion)
        {
            DatabaseConnection db = new DatabaseConnection();
            using (MySqlConnection conn = db.GetConnection())
            {
                try
                {
                    conn.Open();
                    // Enviamos el nombre del usuario que está usando la app y la acción
                    string sql = "INSERT INTO log_actividad (admin_user, accion) VALUES (@u, @a)";
                    MySqlCommand cmd = new MySqlCommand(sql, conn);

                    // Si usuarioLogueado es null, pondrá "Admin_Manual" para que no de error
                    cmd.Parameters.AddWithValue("@u", string.IsNullOrEmpty(usuarioLogueado) ? "Admin_Manual" : usuarioLogueado);
                    cmd.Parameters.AddWithValue("@a", accion);

                    cmd.ExecuteNonQuery();
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error: " + ex.Message);
                }
            }
        }

        // --- CONFIGURACIÓN DE LA INTERFAZ ---
        private void ConfigurarEntornoTotal(string nombreUsuario, string rol)
        {
            // Botón de Usuario
            if (this.btnUsuario != null)
            {
                this.btnUsuario.Text = "👤 " + nombreUsuario;
                if (rol == "Admin")
                    this.btnUsuario.Click += (s, e) => MostrarVista("admin");
                else
                    this.btnUsuario.Enabled = false;
            }

            // Eventos de los botones laterales para cambiar de vista
            if (this.btnDestacados != null) this.btnDestacados.Click += (s, e) => MostrarVista("juegos");
            if (this.btnMisJuegos != null) this.btnMisJuegos.Click += (s, e) => MostrarVista("juegos");
            if (this.btnTienda != null) this.btnTienda.Click += (s, e) => MostrarVista("juegos");

            // Estilos del Panel de Administración
            Color colorFondoOscuro = Color.FromArgb(15, 15, 30);
            Color colorCajaTexto = Color.FromArgb(30, 30, 50);
            Color colorNeonAzul = Color.Cyan;
            Color colorNeonRosa = Color.Magenta;
            Color colorNeonRojo = Color.FromArgb(255, 50, 50);
            Font fuenteBold = new Font("Segoe UI", 10F, FontStyle.Bold);

            // Crear Panel Admin dinámicamente si no está en el Designer
            panelAdmin = new Panel()
            {
                Size = new Size(780, 520),
                Location = new Point(220, 80),
                BackColor = colorFondoOscuro,
                Visible = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            this.Controls.Add(panelAdmin);

            // Buscador
            txtBuscar = new TextBox() { Location = new Point(30, 25), Size = new Size(250, 25), BackColor = colorCajaTexto, ForeColor = colorNeonAzul, PlaceholderText = "🔍 Buscar usuario...", BorderStyle = BorderStyle.FixedSingle };
            txtBuscar.TextChanged += (s, e) => {
                DataTable dt = tablaUsuarios.DataSource as DataTable;
                if (dt != null) dt.DefaultView.RowFilter = $"NombreUsuario LIKE '%{txtBuscar.Text}%'";
            };
            panelAdmin.Controls.Add(txtBuscar);

            // Campos de Edición
            txtNuevoUser = new TextBox() { Location = new Point(30, 70), Size = new Size(110, 25), BackColor = colorCajaTexto, ForeColor = Color.White, PlaceholderText = "Usuario", BorderStyle = BorderStyle.FixedSingle };
            txtNuevoPass = new TextBox() { Location = new Point(150, 70), Size = new Size(110, 25), BackColor = colorCajaTexto, ForeColor = Color.White, PlaceholderText = "Pass", PasswordChar = '•', BorderStyle = BorderStyle.FixedSingle };
            txtEmail = new TextBox() { Location = new Point(270, 70), Size = new Size(150, 25), BackColor = colorCajaTexto, ForeColor = Color.White, PlaceholderText = "Email", BorderStyle = BorderStyle.FixedSingle };

            comboRol = new ComboBox() { Location = new Point(430, 70), Size = new Size(90, 25), BackColor = colorCajaTexto, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            comboRol.Items.AddRange(new string[] { "Admin", "Nominal" });

            comboEstado = new ComboBox() { Location = new Point(530, 70), Size = new Size(90, 25), BackColor = colorCajaTexto, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            comboEstado.Items.AddRange(new string[] { "Activo", "Baneado" });

            panelAdmin.Controls.AddRange(new Control[] { txtNuevoUser, txtNuevoPass, txtEmail, comboRol, comboEstado });

            // DataGridView
            tablaUsuarios = new DataGridView();
            tablaUsuarios.Location = new Point(30, 110);
            tablaUsuarios.Size = new Size(590, 360);
            tablaUsuarios.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tablaUsuarios.BackgroundColor = colorFondoOscuro;
            tablaUsuarios.BorderStyle = BorderStyle.None;
            tablaUsuarios.RowHeadersVisible = false;
            tablaUsuarios.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            tablaUsuarios.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            tablaUsuarios.AllowUserToAddRows = false;
            tablaUsuarios.ReadOnly = true;
            tablaUsuarios.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(25, 20, 45);
            tablaUsuarios.ColumnHeadersDefaultCellStyle.ForeColor = colorNeonAzul;
            tablaUsuarios.DefaultCellStyle.BackColor = colorCajaTexto;
            tablaUsuarios.DefaultCellStyle.ForeColor = Color.White;

            tablaUsuarios.CellClick += tablaUsuarios_CellClick;
            panelAdmin.Controls.Add(tablaUsuarios);

            // Botones de Acción
            void Estilar(Button b, Color c)
            {
                b.FlatStyle = FlatStyle.Flat; b.ForeColor = c; b.FlatAppearance.BorderColor = c;
                b.Size = new Size(110, 35); b.Font = fuenteBold; b.Cursor = Cursors.Hand;
                b.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            }

            btnGuardarAccion = new Button { Text = "💾 AÑADIR", Location = new Point(640, 110) };
            Estilar(btnGuardarAccion, colorNeonAzul);
            btnGuardarAccion.Click += btnGuardar_Click;

            btnEditarAccion = new Button { Text = "✏️ EDITAR", Location = new Point(640, 160) };
            Estilar(btnEditarAccion, colorNeonRosa);
            btnEditarAccion.Click += btnEditar_Click;

            btnEliminarAccion = new Button { Text = "🗑️ BORRAR", Location = new Point(640, 210) };
            Estilar(btnEliminarAccion, colorNeonRojo);
            btnEliminarAccion.Click += btnEliminar_Click;

            panelAdmin.Controls.AddRange(new Control[] { btnGuardarAccion, btnEditarAccion, btnEliminarAccion });
        }

        private void MostrarVista(string vista)
        {
            bool esAdmin = (vista == "admin");
            panelAdmin.Visible = esAdmin;
            if (this.flowPanelJuegos != null) this.flowPanelJuegos.Visible = !esAdmin;
            if (esAdmin) panelAdmin.BringToFront();
        }

        // --- LÓGICA DE DATOS ---

        private void CargarDatos()
        {
            DatabaseConnection db = new DatabaseConnection();
            using (MySqlConnection conn = db.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = "SELECT NombreUsuario, email, rol, estado FROM usuarios";
                    MySqlDataAdapter da = new MySqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    tablaUsuarios.DataSource = dt;
                }
                catch (Exception ex) { MessageBox.Show("Error al cargar datos: " + ex.Message); }
            }
        }

        private void tablaUsuarios_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow fila = tablaUsuarios.Rows[e.RowIndex];
                usuarioOriginalParaEditar = fila.Cells["NombreUsuario"].Value.ToString();
                txtNuevoUser.Text = usuarioOriginalParaEditar;
                txtEmail.Text = fila.Cells["email"].Value.ToString();
                comboRol.SelectedItem = fila.Cells["rol"].Value.ToString();
                comboEstado.SelectedItem = fila.Cells["estado"].Value.ToString();
            }
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNuevoUser.Text)) return;
            DatabaseConnection db = new DatabaseConnection();
            using (MySqlConnection conn = db.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = "INSERT INTO usuarios (NombreUsuario, Contrasena, email, rol, estado) VALUES (@u, @p, @e, @r, @s)";
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@u", txtNuevoUser.Text);
                    cmd.Parameters.AddWithValue("@p", EncriptarPass(txtNuevoPass.Text));
                    cmd.Parameters.AddWithValue("@e", txtEmail.Text);
                    cmd.Parameters.AddWithValue("@r", comboRol.SelectedItem?.ToString() ?? "Nominal");
                    cmd.Parameters.AddWithValue("@s", comboEstado.SelectedItem?.ToString() ?? "Activo");
                    cmd.ExecuteNonQuery();

                    RegistrarLog("Añadió usuario: " + txtNuevoUser.Text); // LOG
                    CargarDatos();
                    LimpiarCampos();
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            }
        }

        private void btnEditar_Click(object sender, EventArgs e)
        {
            if (usuarioOriginalParaEditar == null) return;
            DatabaseConnection db = new DatabaseConnection();
            using (MySqlConnection conn = db.GetConnection())
            {
                try
                {
                    conn.Open();
                    string query = "UPDATE usuarios SET NombreUsuario=@u, email=@e, rol=@r, estado=@s";
                    if (!string.IsNullOrWhiteSpace(txtNuevoPass.Text)) query += ", Contrasena=@p";
                    query += " WHERE NombreUsuario=@old";

                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@u", txtNuevoUser.Text);
                    cmd.Parameters.AddWithValue("@e", txtEmail.Text);
                    cmd.Parameters.AddWithValue("@r", comboRol.SelectedItem?.ToString());
                    cmd.Parameters.AddWithValue("@s", comboEstado.SelectedItem?.ToString());
                    cmd.Parameters.AddWithValue("@old", usuarioOriginalParaEditar);
                    if (!string.IsNullOrWhiteSpace(txtNuevoPass.Text)) cmd.Parameters.AddWithValue("@p", EncriptarPass(txtNuevoPass.Text));

                    cmd.ExecuteNonQuery();
                    RegistrarLog("Editó usuario: " + usuarioOriginalParaEditar); // LOG
                    CargarDatos();
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            }
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            if (tablaUsuarios.SelectedRows.Count == 0) return;
            string user = tablaUsuarios.SelectedRows[0].Cells["NombreUsuario"].Value.ToString();

            if (MessageBox.Show("¿Borrar a " + user + "?", "Atención", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                DatabaseConnection db = new DatabaseConnection();
                using (MySqlConnection conn = db.GetConnection())
                {
                    try
                    {
                        conn.Open();
                        MySqlCommand cmd = new MySqlCommand("DELETE FROM usuarios WHERE NombreUsuario=@u", conn);
                        cmd.Parameters.AddWithValue("@u", user);
                        cmd.ExecuteNonQuery();

                        RegistrarLog("Eliminó usuario: " + user); // LOG
                        CargarDatos();
                    }
                    catch (Exception ex) { MessageBox.Show(ex.Message); }
                }
            }
        }

        private void LimpiarCampos()
        {
            txtNuevoUser.Clear(); txtNuevoPass.Clear(); txtEmail.Clear();
        }

        private string EncriptarPass(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return "";
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(texto));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes) builder.Append(b.ToString("x2"));
                return builder.ToString();
            }
        }
    }
}