using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace BubbleSteam
{
    public class SteamAccount
    {
        public string SteamID64 { get; set; } = "";
        public string AccountName { get; set; } = "";
        public string PersonaName { get; set; } = "";
        public bool IsMostRecent { get; set; } = false;
        public bool WantsOfflineMode { get; set; } = false;

        public string FriendCode
        {
            get
            {
                if (ulong.TryParse(SteamID64, out ulong id))
                    return (id - 76561197960265728).ToString();
                return "Inconnu";
            }
        }
    }

    public partial class MainWindow : Window
    {
        private string currentLaunchOptions = "";
        private DispatcherTimer gameWatcherTimer;
        private System.Windows.Forms.NotifyIcon trayIcon = new System.Windows.Forms.NotifyIcon();

        private string currentLang = "en";
        private const string APP_VERSION = "v8.0.4OST";

        public MainWindow()
        {
            InitializeComponent();
            LoadSteamAccounts();
            CheckStartupStatus();
            LoadSettings();
            SetupTrayIcon();

            gameWatcherTimer = new DispatcherTimer();
            gameWatcherTimer.Interval = TimeSpan.FromSeconds(2);
            gameWatcherTimer.Tick += GameWatcherTimer_Tick;
            gameWatcherTimer.Start();
        }

        // --- GESTION DES PARAMETRES ET TRADUCTION ---
        private void SaveSetting(string key, object value)
        {
            Registry.SetValue(@"HKEY_CURRENT_USER\Software\BubbleSteam", key, value);
        }

        private object? LoadSetting(string key)
        {
            return Registry.GetValue(@"HKEY_CURRENT_USER\Software\BubbleSteam", key, null);
        }

        private void LoadSettings()
        {
            object? onTop = LoadSetting("AlwaysOnTop");
            MenuAlwaysOnTop.IsChecked = onTop != null ? Convert.ToInt32(onTop) == 1 : true;
            this.Topmost = MenuAlwaysOnTop.IsChecked;

            object? hideInGames = LoadSetting("HideInGames");
            MenuHideInGames.IsChecked = hideInGames != null ? Convert.ToInt32(hideInGames) == 1 : false;

            object? disableUpd = LoadSetting("DisableUpdates");
            MenuDisableUpdates.IsChecked = disableUpd != null ? Convert.ToInt32(disableUpd) == 1 : false;

            object? langStr = LoadSetting("Language");
            currentLang = langStr?.ToString() ?? "en";

            object? savedOptions = Registry.GetValue(@"HKEY_CURRENT_USER\Software\BubbleSteam", "LaunchOptions", null);
            currentLaunchOptions = savedOptions?.ToString() ?? "";

            ApplyLanguage();
        }

        private string Translate(string en, string fr, string es, string de, string it)
        {
            switch (currentLang)
            {
                case "fr": return fr;
                case "es": return es;
                case "de": return de;
                case "it": return it;
                default: return en;
            }
        }

        private void ApplyLanguage()
        {
            ContextMenu? trayMenu = this.FindResource("TrayMenu") as ContextMenu;
            if (trayMenu != null)
            {
                ((MenuItem)trayMenu.Items[2]).Header = Translate("Open Official Website", "Site Officiel", "Sitio Web Oficial", "Offizielle Website", "Sito Ufficiale");
                ((MenuItem)trayMenu.Items[3]).Header = Translate("Check for Updates", "Vérifier les mises à jour", "Buscar actualizaciones", "Auf Updates prüfen", "Controlla aggiornamenti");
                ((MenuItem)trayMenu.Items[4]).Header = Translate("Language", "Langue", "Idioma", "Sprache", "Lingua");
                ((MenuItem)trayMenu.Items[8]).Header = Translate("Exit", "Quitter", "Salir", "Beenden", "Esci");

                MenuItem langMenu = (MenuItem)trayMenu.Items[4];
                foreach (MenuItem item in langMenu.Items)
                {
                    item.IsChecked = (item.Tag?.ToString() == currentLang);
                }
            }
            UpdateTrayHideText();

            MenuExitSteam.Header = Translate("Exit Steam", "Quitter Steam", "Salir de Steam", "Steam beenden", "Esci da Steam");
            MenuRestartSteam.Header = Translate("Restart Steam", "Redémarrer Steam", "Reiniciar Steam", "Steam neu starten", "Riavvia Steam");
            MenuCurrentAccountList.Header = Translate("Current Steam Account", "Compte Steam Actuel", "Cuenta actual de Steam", "Aktuelles Steam-Konto", "Account Steam Corrente");

            MenuLaunchOptions.Header = Translate("Launch Steam Options", "Options de lancement Steam", "Opciones de lanzamiento", "Startoptionen", "Opzioni di avvio");
            MenuNewLogin.Header = Translate("New login", "Nouvelle connexion", "Nuevo inicio de sesión", "Neue Anmeldung", "Nuovo login");
            MenuNormalStart.Header = Translate("Normal start", "Démarrage normal", "Inicio normal", "Normaler Start", "Avvio normale");
            MenuSetLaunchOptions.Header = Translate("Set Launch Options", "Définir les options", "Establecer opciones", "Optionen festlegen", "Imposta opzioni");
            MenuLaunchWithSteam.Header = Translate("Launch with Steam", "Lancer avec Steam", "Iniciar con Steam", "Mit Steam starten", "Avvia con Steam");

            MenuUnlockSolution.Header = Translate("Unlock Steam Solution", "Solution de déblocage Steam", "Solución de desbloqueo", "Steam entsperren", "Sblocca Steam");
            MenuDisableUpdates.Header = Translate("Disable Game Updates", "Désactiver les màj des jeux", "Desactivar act. de juegos", "Spielupdates deaktivieren", "Disabilita agg. giochi");

            MenuOpenSteamFolder.Header = Translate("Open Steam Folder", "Ouvrir le dossier Steam", "Abrir carpeta de Steam", "Steam-Ordner öffnen", "Apri cartella Steam");
            MenuFolderSteam.Header = Translate("Steam Folder", "Dossier Steam", "Carpeta de Steam", "Steam-Ordner", "Cartella Steam");
            MenuFolderConfig.Header = Translate("Steam Config", "Configuration Steam", "Configuración de Steam", "Steam-Konfig", "Config. Steam");
            MenuFolderManifests.Header = Translate("Steam Manifests", "Manifestes Steam", "Manifiestos de Steam", "Steam-Manifeste", "Manifest Steam");
            MenuFolderApps.Header = Translate("Steam Apps", "Applications Steam", "Aplicaciones de Steam", "Steam-Apps", "App Steam");
            MenuFolderUserData.Header = Translate("Steam User Data", "Données Utilisateur Steam", "Datos de usuario", "Benutzerdaten", "Dati utente Steam");

            MenuSearchForGames.Header = Translate("Search for Games", "Rechercher des jeux", "Buscar juegos", "Nach Spielen suchen", "Cerca giochi");
            MenuAccessSteam.Header = Translate("Access Steam", "Accéder à Steam", "Acceder a Steam", "Steam öffnen", "Accedi a Steam");
            MenuAccessSteamDB.Header = Translate("Access SteamDB", "Accéder à SteamDB", "Acceder a SteamDB", "SteamDB öffnen", "Accedi a SteamDB");
            MenuAccessSteamUI.Header = Translate("Access SteamUI", "Accéder à SteamUI", "Acceder a SteamUI", "SteamUI öffnen", "Accedi a SteamUI");

            MenuFloatingWindowSettings.Header = Translate("Floating Window Settings", "Paramètres de la Fenêtre", "Ajustes de ventana", "Fenstereinstellungen", "Impostazioni Finestra");
            MenuAlwaysOnTop.Header = Translate("Always on top", "Toujours au premier plan", "Siempre arriba", "Immer im Vordergrund", "Sempre in primo piano");
            MenuHideInGames.Header = Translate("Hide Floating Window in Games", "Masquer la fenêtre en jeu", "Ocultar en juegos", "In Spielen verstecken", "Nascondi nei giochi");

            MenuExitBubble.Header = Translate("Exit BubbleSteam", "Quitter BubbleSteam", "Salir de BubbleSteam", "BubbleSteam beenden", "Esci da BubbleSteam");

            LoadSteamAccounts();
        }

        private void MenuLang_Click(object sender, RoutedEventArgs e)
        {
            currentLang = ((MenuItem)sender).Tag?.ToString() ?? "en";
            SaveSetting("Language", currentLang);
            ApplyLanguage();

            ContextMenu? trayMenu = this.FindResource("TrayMenu") as ContextMenu;
            if (trayMenu != null)
            {
                trayMenu.IsOpen = false;
            }
        }

        // --- L'ICONE DE LA BARRE DES TÂCHES ---
        private void SetupTrayIcon()
        {
            string exePath = Environment.ProcessPath ?? "";
            if (!string.IsNullOrEmpty(exePath))
            {
                trayIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
            }

            trayIcon.Text = "BubbleSteam";
            trayIcon.Visible = true;

            trayIcon.MouseClick += (s, e) => {
                if (e.Button == System.Windows.Forms.MouseButtons.Right)
                {
                    ContextMenu? trayMenu = this.FindResource("TrayMenu") as ContextMenu;
                    if (trayMenu != null)
                    {
                        this.Activate();
                        trayMenu.PlacementTarget = this;
                        trayMenu.IsOpen = true;
                    }
                }
                else if (e.Button == System.Windows.Forms.MouseButtons.Left)
                {
                    LaunchSteam(currentLaunchOptions);
                }
            };
        }

        private void MenuTrayWebsite_Click(object sender, RoutedEventArgs e) => OpenUrl("https://github.com/TAEDIUM-OFFICIEL/LuaTool-OST");

        // --- MISE A JOUR GITHUB VERS TON REPO ---
        private async void MenuTrayUpdates_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("User-Agent", "BubbleSteam-Updater");
                    string repoUrl = "https://api.github.com/repos/TAEDIUM-OFFICIEL/LuaTool-OST/releases/latest";
                    HttpResponseMessage response = await client.GetAsync(repoUrl);

                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync();
                        string searchString = "\"tag_name\":";
                        int index = json.IndexOf(searchString);

                        if (index != -1)
                        {
                            int startQuote = json.IndexOf("\"", index + searchString.Length);
                            int endQuote = json.IndexOf("\"", startQuote + 1);
                            string latestVersion = json.Substring(startQuote + 1, endQuote - startQuote - 1);

                            if (latestVersion.Contains(APP_VERSION))
                            {
                                string msgUpToDate = Translate("BubbleSteam is up to date!", "BubbleSteam est à jour !", "¡BubbleSteam está actualizado!", "BubbleSteam ist aktuell!", "BubbleSteam è aggiornato!");
                                MessageBox.Show(msgUpToDate, "Update", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                            else
                            {
                                // J'ai découpé les textes ici pour empêcher les bugs au copier-coller !
                                string en = $"A new version ({latestVersion}) is available!\nDo you want to download it?";
                                string fr = $"Une nouvelle version ({latestVersion}) est disponible !\nVoulez-vous la télécharger ?";
                                string es = $"¡Hay una nueva versión ({latestVersion})!\n¿Quieres descargarla?";
                                string de = $"Eine neue Version ({latestVersion}) ist verfügbar!\nMöchten Sie sie herunterladen?";
                                string it = $"È disponibile una nuova versione ({latestVersion})!\nVuoi scaricarla?";

                                string msg = Translate(en, fr, es, de, it);
                                string title = Translate("Update available", "Mise à jour disponible", "Actualización disponible", "Update verfügbar", "Aggiornamento disponibile");

                                MessageBoxResult result = MessageBox.Show(msg, title, MessageBoxButton.YesNo, MessageBoxImage.Information);

                                if (result == MessageBoxResult.Yes)
                                    OpenUrl("https://github.com/TAEDIUM-OFFICIEL/LuaTool-OST/releases/latest");
                            }
                        }
                    }
                    else
                    {
                        string errGit = Translate("Could not find the latest release on GitHub.", "Impossible de trouver la dernière version sur GitHub.", "No se pudo encontrar la última versión en GitHub.", "Die neueste Version konnte auf GitHub nicht gefunden werden.", "Impossibile trovare l'ultima versione su GitHub.");
                        MessageBox.Show(errGit, "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                string errNet = Translate("Network error: ", "Erreur réseau : ", "Error de red: ", "Netzwerkfehler: ", "Errore di rete: ");
                MessageBox.Show(errNet + ex.Message);
            }
        }

        private void UpdateTrayHideText()
        {
            ContextMenu? trayMenu = this.FindResource("TrayMenu") as ContextMenu;
            if (trayMenu != null)
            {
                string hideText = Translate("Hide Floating Window", "Masquer la Fenêtre", "Ocultar Ventana", "Fenster verstecken", "Nascondi Finestra");
                string showText = Translate("Show Floating Window", "Afficher la Fenêtre", "Mostrar Ventana", "Fenster anzeigen", "Mostra Finestra");
                ((MenuItem)trayMenu.Items[6]).Header = this.Visibility == Visibility.Visible ? hideText : showText;
            }
        }

        private void MenuTrayHide_Click(object sender, RoutedEventArgs e)
        {
            this.Visibility = this.Visibility == Visibility.Visible ? Visibility.Hidden : Visibility.Visible;
            UpdateTrayHideText();
        }

        // --- COMPORTEMENT FENETRE ---
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left) this.DragMove();
        }

        private void Window_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            LaunchSteam(currentLaunchOptions);
        }

        // --- SCANNER JEU ---
        private void GameWatcherTimer_Tick(object? sender, EventArgs e)
        {
            if (MenuHideInGames == null || !MenuHideInGames.IsChecked)
            {
                if (this.Visibility == Visibility.Hidden)
                {
                    this.Visibility = Visibility.Visible;
                    UpdateTrayHideText();
                }
                return;
            }

            try
            {
                object? appIdObj = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "RunningAppID", 0);
                int runningAppId = Convert.ToInt32(appIdObj ?? 0);

                if (runningAppId > 0 && this.Visibility == Visibility.Visible)
                {
                    this.Visibility = Visibility.Hidden;
                    UpdateTrayHideText();
                }
                else if (runningAppId == 0 && this.Visibility == Visibility.Hidden)
                {
                    this.Visibility = Visibility.Visible;
                    UpdateTrayHideText();
                }
            }
            catch { }
        }

        // --- REGISTRE STEAM ---
        private string GetSteamPath()
        {
            object? regValue = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null);
            return (regValue as string)?.Replace("/", @"\") ?? @"C:\Program Files (x86)\Steam";
        }

        private string GetSteamExePath()
        {
            object? regValue = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamExe", null);
            return (regValue as string)?.Replace("/", @"\") ?? @"C:\Program Files (x86)\Steam\steam.exe";
        }

        private void KillSteamProcess()
        {
            foreach (var p in Process.GetProcessesByName("steam")) { try { p.Kill(); p.WaitForExit(); } catch { } }
        }

        private void LaunchSteam(string args = "")
        {
            try { Process.Start(GetSteamExePath(), args); } catch { MessageBox.Show(Translate("Launch error.", "Erreur de lancement.", "Error de inicio.", "Startfehler.", "Errore di avvio.")); }
        }

        // --- GESTION DES COMPTES ---
        private void LoadSteamAccounts()
        {
            MenuCurrentAccountList.Items.Clear();
            string steamPath = GetSteamPath();
            string vdfPath = Path.Combine(steamPath, @"config\loginusers.vdf");

            if (!File.Exists(vdfPath)) return;

            string[] lines = File.ReadAllLines(vdfPath);
            SteamAccount? currentAcc = null;

            foreach (string line in lines)
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith("\"7656") && trimmed.EndsWith("\""))
                {
                    currentAcc = new SteamAccount { SteamID64 = trimmed.Replace("\"", "") };
                }
                else if (currentAcc != null)
                {
                    if (trimmed.StartsWith("\"AccountName\"")) currentAcc.AccountName = ExtractVdfValue(trimmed);
                    else if (trimmed.StartsWith("\"PersonaName\"")) currentAcc.PersonaName = ExtractVdfValue(trimmed);
                    else if (trimmed.StartsWith("\"MostRecent\"")) currentAcc.IsMostRecent = ExtractVdfValue(trimmed) == "1";
                    else if (trimmed.StartsWith("\"WantsOfflineMode\"")) currentAcc.WantsOfflineMode = ExtractVdfValue(trimmed) == "1";
                    else if (trimmed == "}")
                    {
                        CreateAccountMenu(currentAcc, steamPath);
                        currentAcc = null;
                    }
                }
            }
        }

        private void CreateAccountMenu(SteamAccount acc, string steamPath)
        {
            string act = Translate(" (Active)", " (Actif)", " (Activo)", " (Aktiv)", " (Attivo)");
            MenuItem accMenu = new MenuItem { Header = (string.IsNullOrEmpty(acc.PersonaName) ? acc.AccountName : acc.PersonaName) + (acc.IsMostRecent ? act : "") };

            void AddCopyableItem(string label, string value)
            {
                MenuItem item = new MenuItem { Header = $"{label} : {value}" };
                string cop = Translate(" copied!", " copié !", " copiado!", " kopiert!", " copiato!");
                item.Click += (s, e) => { Clipboard.SetText(value); MessageBox.Show($"{label}{cop}"); };
                accMenu.Items.Add(item);
            }

            AddCopyableItem(Translate("Account", "Compte", "Cuenta", "Konto", "Account"), acc.AccountName);
            AddCopyableItem("SteamID", acc.SteamID64);
            AddCopyableItem(Translate("Friend Code", "Code Ami", "Código de amigo", "Freundescode", "Codice Amico"), acc.FriendCode);

            string onl = Translate("Go Online", "Passer En Ligne", "Conectarse", "Online gehen", "Vai Online");
            string off = Translate("Go Offline", "Passer Hors-Ligne", "Desconectarse", "Offline gehen", "Vai Offline");
            MenuItem btnMode = new MenuItem { Header = acc.WantsOfflineMode ? onl : off };
            btnMode.Click += (s, e) => ToggleOfflineMode(acc.SteamID64, !acc.WantsOfflineMode);
            accMenu.Items.Add(btnMode);

            MenuItem btnFolder = new MenuItem { Header = Translate("Open Local Folder", "Ouvrir Dossier Local", "Abrir Carpeta Local", "Lokalen Ordner öffnen", "Apri Cartella Locale") };
            btnFolder.Click += (s, e) => Process.Start("explorer.exe", Path.Combine(steamPath, "userdata", acc.FriendCode));
            accMenu.Items.Add(btnFolder);

            accMenu.Items.Add(new Separator());

            MenuItem btnForget = new MenuItem { Header = Translate("Forget this account", "Oublier ce compte", "Olvidar cuenta", "Konto vergessen", "Dimentica account") };
            btnForget.Foreground = new SolidColorBrush(Color.FromRgb(229, 75, 75));
            btnForget.Click += (s, e) => ForgetAccount(acc.SteamID64, acc.FriendCode);
            accMenu.Items.Add(btnForget);

            MenuCurrentAccountList.Items.Add(accMenu);
        }

        private string ExtractVdfValue(string line)
        {
            int lastQuote = line.LastIndexOf('"');
            int prevQuote = line.LastIndexOf('"', lastQuote - 1);
            return (lastQuote > 0 && prevQuote >= 0) ? line.Substring(prevQuote + 1, lastQuote - prevQuote - 1) : "";
        }

        private void ForgetAccount(string steamId, string friendCode)
        {
            string en = "Are you sure you want to delete this account's data?";
            string fr = "Es-tu sûr de vouloir supprimer les données de ce compte ?";
            string es = "¿Estás seguro de eliminar los datos de esta cuenta?";
            string de = "Sind Sie sicher, dass Sie die Daten löschen möchten?";
            string it = "Sei sicuro di voler eliminare i dati?";

            string msg = Translate(en, fr, es, de, it);
            string title = Translate("Forget account", "Oublier le compte", "Olvidar cuenta", "Konto vergessen", "Dimentica account");
            MessageBoxResult result = MessageBox.Show(msg, title, MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                string steamPath = GetSteamPath();
                string vdfPath = Path.Combine(steamPath, @"config\loginusers.vdf");

                if (File.Exists(vdfPath))
                {
                    string[] lines = File.ReadAllLines(vdfPath);
                    List<string> newLines = new List<string>();
                    bool skipBlock = false;

                    foreach (string line in lines)
                    {
                        string trimmed = line.Trim();
                        if (trimmed.StartsWith("\"7656") && trimmed.EndsWith("\"") && trimmed.Replace("\"", "") == steamId)
                        {
                            skipBlock = true;
                            continue;
                        }
                        if (skipBlock && trimmed == "}")
                        {
                            skipBlock = false;
                            continue;
                        }
                        if (!skipBlock) newLines.Add(line);
                    }
                    File.WriteAllLines(vdfPath, newLines);
                }

                string userDir = Path.Combine(steamPath, "userdata", friendCode);
                if (Directory.Exists(userDir))
                {
                    Directory.Delete(userDir, true);
                }

                string success = Translate("Account successfully forgotten!", "Compte oublié avec succès !", "¡Cuenta olvidada con éxito!", "Konto erfolgreich vergessen!", "Account dimenticato con successo!");
                MessageBox.Show(success);
                LoadSteamAccounts();
            }
            catch (Exception ex)
            {
                string errDel = Translate("Error during deletion: ", "Erreur lors de la suppression : ", "Error al eliminar: ", "Fehler beim Löschen: ", "Errore durante l'eliminazione: ");
                MessageBox.Show(errDel + ex.Message);
            }
        }

        private void ToggleOfflineMode(string steamId, bool makeOffline)
        {
            try
            {
                string vdfPath = Path.Combine(GetSteamPath(), @"config\loginusers.vdf");
                string[] lines = File.ReadAllLines(vdfPath);
                List<string> newLines = new List<string>();
                bool inTarget = false;

                foreach (string line in lines)
                {
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("\"7656") && trimmed.EndsWith("\"")) inTarget = (trimmed.Replace("\"", "") == steamId);

                    if (inTarget && trimmed.StartsWith("\"WantsOfflineMode\""))
                    {
                        newLines.Add(line.Substring(0, line.IndexOf("\"")) + "\"WantsOfflineMode\"\t\t\"" + (makeOffline ? "1" : "0") + "\"");
                        continue;
                    }
                    newLines.Add(line);
                }
                File.WriteAllLines(vdfPath, newLines);
                KillSteamProcess(); LaunchSteam(currentLaunchOptions); LoadSteamAccounts();
            }
            catch (Exception ex) { MessageBox.Show(Translate("Error: ", "Erreur : ", "Error: ", "Fehler: ", "Errore: ") + ex.Message); }
        }

        // --- OPTIONS ---
        private void MenuNormalStart_Click(object sender, RoutedEventArgs e) => LaunchSteam(currentLaunchOptions);

        private void MenuNewLogin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Registry.SetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "AutoLoginUser", "");
                Registry.SetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "RememberPassword", 0);
            }
            catch { }
            KillSteamProcess(); LaunchSteam(currentLaunchOptions);
        }

        private void MenuSetLaunchOptions_Click(object sender, RoutedEventArgs e)
        {
            Window prompt = new Window()
            {
                Width = 350,
                Height = 150,
                Title = Translate("Set Launch Options", "Définir les options", "Establecer opciones", "Optionen festlegen", "Imposta opzioni"),
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                WindowStyle = WindowStyle.ToolWindow,
                Background = new SolidColorBrush(Color.FromRgb(33, 33, 33)),
                Topmost = true
            };

            StackPanel panel = new StackPanel() { Margin = new Thickness(15) };
            string t = Translate("Launch parameters (e.g. -dev -console):", "Paramètres de lancement (ex: -dev -console) :", "Parámetros (ej. -dev -console):", "Startparameter (z.B. -dev):", "Parametri di avvio (es. -dev):");
            panel.Children.Add(new TextBlock() { Text = t, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 10) });
            TextBox textBox = new TextBox() { Text = currentLaunchOptions, Background = Brushes.LightGray, Margin = new Thickness(0, 0, 0, 15) };
            panel.Children.Add(textBox);
            Button btnOk = new Button() { Content = Translate("Save", "Sauvegarder", "Guardar", "Speichern", "Salva"), Width = 100, HorizontalAlignment = HorizontalAlignment.Right };
            btnOk.Click += (s, ev) => { prompt.DialogResult = true; };
            panel.Children.Add(btnOk);

            prompt.Content = panel;
            if (prompt.ShowDialog() == true)
            {
                currentLaunchOptions = textBox.Text;
                Registry.SetValue(@"HKEY_CURRENT_USER\Software\BubbleSteam", "LaunchOptions", currentLaunchOptions);
            }
        }

        private void CheckStartupStatus()
        {
            try
            {
                RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", false);
                if (key?.GetValue("BubbleSteam") != null)
                    MenuLaunchWithSteam.IsChecked = true;
            }
            catch { }
        }

        private void MenuLaunchWithSteam_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                if (key != null)
                {
                    if ((sender as MenuItem)?.IsChecked == true)
                    {
                        string processPath = Environment.ProcessPath ?? "";
                        key.SetValue("BubbleSteam", processPath);
                    }
                    else
                    {
                        key.DeleteValue("BubbleSteam", false);
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(Translate("Registry error: ", "Erreur de registre : ", "Error de registro: ", "Registrierungsfehler: ", "Errore di registro: ") + ex.Message); }
        }

        private void MenuDisableUpdates_Click(object sender, RoutedEventArgs e)
        {
            bool disable = (sender as MenuItem)?.IsChecked ?? false;
            SaveSetting("DisableUpdates", disable ? 1 : 0);

            try
            {
                string appsPath = Path.Combine(GetSteamPath(), "steamapps");
                if (Directory.Exists(appsPath))
                {
                    string[] manifests = Directory.GetFiles(appsPath, "appmanifest_*.acf");
                    foreach (string file in manifests)
                    {
                        string content = File.ReadAllText(file);
                        if (disable)
                            content = content.Replace("\"AutoUpdateBehavior\"\t\t\"0\"", "\"AutoUpdateBehavior\"\t\t\"1\"");
                        else
                            content = content.Replace("\"AutoUpdateBehavior\"\t\t\"1\"", "\"AutoUpdateBehavior\"\t\t\"0\"");
                        File.WriteAllText(file, content);
                    }
                    string m1 = Translate("Background updates disabled!", "Mises à jour en arrière-plan désactivées !", "¡Actualizaciones desactivadas!", "Hintergrund-Updates deaktiviert!", "Aggiornamenti in background disabilitati!");
                    string m2 = Translate("Updates re-enabled!", "Mises à jour réactivées !", "¡Actualizaciones reactivadas!", "Updates wieder aktiviert!", "Aggiornamenti riattivati!");
                    MessageBox.Show(disable ? m1 : m2);
                }
            }
            catch (Exception ex) { MessageBox.Show(Translate("Error: ", "Erreur : ", "Error: ", "Fehler: ", "Errore: ") + ex.Message); }
        }

        private void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }

        private void MenuAccessSteam_Click(object sender, RoutedEventArgs e) => OpenUrl("steam://store");
        private void MenuAccessSteamDB_Click(object sender, RoutedEventArgs e) => OpenUrl("https://steamdb.info/");
        private void MenuAccessSteamUI_Click(object sender, RoutedEventArgs e) => OpenUrl("steam://nav/games");

        private void OpenSteamSubFolder(string subPath)
        {
            try
            {
                string targetPath = Path.Combine(GetSteamPath(), subPath);
                if (subPath == @"config\lua" && !Directory.Exists(targetPath)) Directory.CreateDirectory(targetPath);
                if (Directory.Exists(targetPath)) Process.Start("explorer.exe", targetPath);
            }
            catch { }
        }

        private void MenuFolderSteam_Click(object sender, RoutedEventArgs e) => OpenSteamSubFolder("");
        private void MenuFolderConfig_Click(object sender, RoutedEventArgs e) => OpenSteamSubFolder("config");
        private void MenuFolderLua_Click(object sender, RoutedEventArgs e) => OpenSteamSubFolder(@"config\lua");
        private void MenuFolderManifests_Click(object sender, RoutedEventArgs e) => OpenSteamSubFolder("steamapps");
        private void MenuFolderApps_Click(object sender, RoutedEventArgs e) => OpenSteamSubFolder(@"steamapps\common");
        private void MenuFolderUserData_Click(object sender, RoutedEventArgs e) => OpenSteamSubFolder("userdata");

        private void MenuAlwaysOnTop_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = (sender as MenuItem)?.IsChecked ?? false;
            this.Topmost = isChecked;
            SaveSetting("AlwaysOnTop", isChecked ? 1 : 0);
        }

        private void MenuHideInGames_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = (sender as MenuItem)?.IsChecked ?? false;
            SaveSetting("HideInGames", isChecked ? 1 : 0);
        }

        private void MenuExitSteam_Click(object sender, RoutedEventArgs e) => KillSteamProcess();
        private void MenuRestartSteam_Click(object sender, RoutedEventArgs e) { KillSteamProcess(); LaunchSteam(currentLaunchOptions); }

        private void MenuExitBubble_Click(object sender, RoutedEventArgs e)
        {
            trayIcon.Dispose();
            Application.Current.Shutdown();
        }
    }
}