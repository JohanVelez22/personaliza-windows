namespace PersonalizaWindows.Core.Localizacion;

public sealed record Idioma(string Codigo, string Nombre);

/// <summary>
/// Idiomas de la interfaz. El texto original de la app está en español; aquí está su traducción a los idiomas
/// más usados. Lo que aún no tiene traducción se queda en español (nunca se muestra una clave vacía).
/// </summary>
public static class Idiomas
{
    public const string PorDefecto = "es";

    public static IReadOnlyList<Idioma> Todos { get; } =
    [
        new("es", "Español"),
        new("en", "English"),
        new("pt", "Português"),
        new("fr", "Français"),
        new("de", "Deutsch"),
    ];

    private static string _actual = PorDefecto;

    /// <summary>Código del idioma elegido (es, en, pt, fr, de).</summary>
    public static string Actual
    {
        get => _actual;
        set => _actual = Existe(value) ? value! : PorDefecto;
    }

    public static bool Existe(string? codigo) => Todos.Any(i => i.Codigo == codigo);

    /// <summary>Idioma sugerido según el de Windows (solo se sugiere; el usuario elige).</summary>
    public static string Sugerido(string? culturaWindows)
    {
        var codigo = (culturaWindows ?? string.Empty).Split('-')[0].ToLowerInvariant();
        return Existe(codigo) ? codigo : PorDefecto;
    }

    /// <summary>Traduce un texto en español al idioma actual. Si no hay traducción, devuelve el mismo texto.</summary>
    public static string T(string? espanol) => T(espanol, _actual);

    public static string T(string? espanol, string idioma)
    {
        if (string.IsNullOrEmpty(espanol) || idioma == PorDefecto) return espanol ?? string.Empty;
        var columna = Columna(idioma);
        if (columna < 0) return espanol;
        return Textos.TryGetValue(espanol, out var t) && columna < t.Length && !string.IsNullOrEmpty(t[columna]) ? t[columna] : espanol;
    }

    /// <summary>¿Hay traducción de este texto para todos los idiomas?</summary>
    public static bool TieneTraduccion(string espanol) => Textos.TryGetValue(espanol, out var t) && t.Length == 4 && t.All(x => !string.IsNullOrWhiteSpace(x));

    public static IEnumerable<string> Claves => Textos.Keys;

    /// <summary>"Paso 3 de 10 · Fondo animado" en el idioma actual.</summary>
    public static string PasoDe(int numero, int total, string titulo) => _actual switch
    {
        "en" => $"Step {numero} of {total} · {T(titulo)}",
        "pt" => $"Passo {numero} de {total} · {T(titulo)}",
        "fr" => $"Étape {numero} sur {total} · {T(titulo)}",
        "de" => $"Schritt {numero} von {total} · {T(titulo)}",
        _ => $"Paso {numero} de {total} · {titulo}",
    };

    private static int Columna(string idioma) => idioma switch { "en" => 0, "pt" => 1, "fr" => 2, "de" => 3, _ => -1 };

    // Español → [inglés, portugués, francés, alemán]
    private static readonly Dictionary<string, string[]> Textos = new(StringComparer.Ordinal)
    {
        // Pasos del asistente
        ["Bienvenida"] = ["Welcome", "Boas-vindas", "Bienvenue", "Willkommen"],
        ["Plantilla"] = ["Template", "Modelo", "Modèle", "Vorlage"],
        ["Fondo animado"] = ["Animated wallpaper", "Papel de parede animado", "Fond animé", "Animiertes Hintergrundbild"],
        ["Widgets"] = ["Widgets", "Widgets", "Widgets", "Widgets"],
        ["Barra y ventanas"] = ["Taskbar and windows", "Barra e janelas", "Barre et fenêtres", "Taskleiste und Fenster"],
        ["Cursores"] = ["Cursors", "Cursores", "Curseurs", "Mauszeiger"],
        ["Terminal"] = ["Terminal", "Terminal", "Terminal", "Terminal"],
        ["Sandbox y Linux"] = ["Sandbox and Linux", "Sandbox e Linux", "Sandbox et Linux", "Sandbox und Linux"],
        ["Windows y detalles"] = ["Windows and details", "Windows e detalhes", "Windows et détails", "Windows und Details"],
        ["Resumen"] = ["Summary", "Resumo", "Résumé", "Zusammenfassung"],
        ["Revisamos tu PC y lo que ya tienes instalado."] = ["We check your PC and what you already have installed.", "Verificamos seu PC e o que você já tem instalado.", "Nous analysons votre PC et ce que vous avez déjà installé.", "Wir prüfen deinen PC und was bereits installiert ist."],
        ["Elige una plantilla según tu estilo: gamer, programador, macOS, estudiante…"] = ["Pick a template for your style: gamer, developer, macOS, student…", "Escolha um modelo para o seu estilo: gamer, programador, macOS, estudante…", "Choisissez un modèle selon votre style : gamer, développeur, macOS, étudiant…", "Wähle eine Vorlage für deinen Stil: Gamer, Entwickler, macOS, Student…"],
        ["Lively Wallpaper pone videos y escenas animadas de fondo."] = ["Lively Wallpaper sets videos and animated scenes as your wallpaper.", "O Lively Wallpaper coloca vídeos e cenas animadas no fundo.", "Lively Wallpaper met des vidéos et des scènes animées en fond d'écran.", "Lively Wallpaper setzt Videos und animierte Szenen als Hintergrund."],
        ["Rainmeter agrega relojes, clima y más al escritorio."] = ["Rainmeter adds clocks, weather and more to your desktop.", "O Rainmeter adiciona relógios, clima e mais à área de trabalho.", "Rainmeter ajoute horloges, météo et plus au bureau.", "Rainmeter fügt Uhren, Wetter und mehr zum Desktop hinzu."],
        ["Windhawk cambia la barra de tareas y el menú Inicio."] = ["Windhawk changes the taskbar and the Start menu.", "O Windhawk muda a barra de tarefas e o menu Iniciar.", "Windhawk modifie la barre des tâches et le menu Démarrer.", "Windhawk ändert die Taskleiste und das Startmenü."],
        ["Los cursores más populares: se instalan para tu usuario y se quitan con un clic."] = ["The most popular cursors: installed for your user and removed with one click.", "Os cursores mais populares: instalados para seu usuário e removidos com um clique.", "Les curseurs les plus populaires : installés pour votre utilisateur et retirés en un clic.", "Die beliebtesten Mauszeiger: für deinen Benutzer installiert, mit einem Klick entfernt."],
        ["Terminal con transparencia, PowerShell 7, Oh My Posh, iconos y autocompletado."] = ["Terminal with transparency, PowerShell 7, Oh My Posh, icons and autocomplete.", "Terminal com transparência, PowerShell 7, Oh My Posh, ícones e autocompletar.", "Terminal avec transparence, PowerShell 7, Oh My Posh, icônes et saisie semi-automatique.", "Terminal mit Transparenz, PowerShell 7, Oh My Posh, Symbolen und Autovervollständigung."],
        ["Windows Sandbox, WSL con Ubuntu y herramientas vistosas de terminal."] = ["Windows Sandbox, WSL with Ubuntu and eye-catching terminal tools.", "Windows Sandbox, WSL com Ubuntu e ferramentas vistosas de terminal.", "Windows Sandbox, WSL avec Ubuntu et des outils de terminal élégants.", "Windows Sandbox, WSL mit Ubuntu und auffällige Terminal-Tools."],
        ["Modo oscuro, color de acento, transparencias y barra de tareas."] = ["Dark mode, accent color, transparency and taskbar.", "Modo escuro, cor de destaque, transparências e barra de tarefas.", "Mode sombre, couleur d'accentuation, transparence et barre des tâches.", "Dunkelmodus, Akzentfarbe, Transparenz und Taskleiste."],
        ["Revisa todo y aplícalo con un clic."] = ["Review everything and apply it with one click.", "Revise tudo e aplique com um clique.", "Vérifiez tout et appliquez-le en un clic.", "Prüfe alles und wende es mit einem Klick an."],

        // Ventana principal
        ["Atrás"] = ["Back", "Voltar", "Retour", "Zurück"],
        ["Saltar"] = ["Skip", "Pular", "Passer", "Überspringen"],
        ["Siguiente"] = ["Next", "Próximo", "Suivant", "Weiter"],
        ["Mis programas"] = ["My programs", "Meus programas", "Mes programmes", "Meine Programme"],
        ["Apariencia"] = ["Appearance", "Aparência", "Apparence", "Darstellung"],
        ["Ver, abrir, actualizar o quitar lo que instalaste"] = ["View, open, update or remove what you installed", "Ver, abrir, atualizar ou remover o que você instalou", "Voir, ouvrir, mettre à jour ou supprimer ce que vous avez installé", "Installiertes ansehen, öffnen, aktualisieren oder entfernen"],
        ["Temas, colores y vidrio de la app"] = ["App themes, colors and glass", "Temas, cores e vidro do app", "Thèmes, couleurs et verre de l'app", "Designs, Farben und Glas der App"],
        ["Importar"] = ["Import", "Importar", "Importer", "Importieren"],
        ["Exportar"] = ["Export", "Exportar", "Exporter", "Exportieren"],
        ["Importar…"] = ["Import…", "Importar…", "Importer…", "Importieren…"],
        ["Exportar…"] = ["Export…", "Exportar…", "Exporter…", "Exportieren…"],

        // Botones y estados comunes
        ["Abrir"] = ["Open", "Abrir", "Ouvrir", "Öffnen"],
        ["Aceptar"] = ["OK", "OK", "OK", "OK"],
        ["Cancelar"] = ["Cancel", "Cancelar", "Annuler", "Abbrechen"],
        ["Activa"] = ["Active", "Ativa", "Actif", "Aktiv"],
        ["Actualizar"] = ["Update", "Atualizar", "Mettre à jour", "Aktualisieren"],
        ["Apagada"] = ["Off", "Desligada", "Désactivée", "Aus"],
        ["Aplicar"] = ["Apply", "Aplicar", "Appliquer", "Anwenden"],
        ["Aplicar ahora"] = ["Apply now", "Aplicar agora", "Appliquer maintenant", "Jetzt anwenden"],
        ["Aplicar todo"] = ["Apply all", "Aplicar tudo", "Tout appliquer", "Alles anwenden"],
        ["Aplicando…"] = ["Applying…", "Aplicando…", "Application…", "Wird angewendet…"],
        ["Buscar actualizaciones"] = ["Check for updates", "Procurar atualizações", "Rechercher des mises à jour", "Nach Updates suchen"],
        ["Comprobando…"] = ["Checking…", "Verificando…", "Vérification…", "Wird geprüft…"],
        ["Comprobando si ya está instalado…"] = ["Checking if it is already installed…", "Verificando se já está instalado…", "Vérification de l'installation…", "Prüfe, ob es bereits installiert ist…"],
        ["Comprobando qué tienes instalado…"] = ["Checking what you have installed…", "Verificando o que você tem instalado…", "Vérification de ce qui est installé…", "Prüfe, was installiert ist…"],
        ["Descargando…"] = ["Downloading…", "Baixando…", "Téléchargement…", "Wird heruntergeladen…"],
        ["Deshacer cambios"] = ["Undo changes", "Desfazer alterações", "Annuler les modifications", "Änderungen rückgängig machen"],
        ["Desinstalar"] = ["Uninstall", "Desinstalar", "Désinstaller", "Deinstallieren"],
        ["Editar"] = ["Edit", "Editar", "Modifier", "Bearbeiten"],
        ["Entendido"] = ["Got it", "Entendi", "Compris", "Verstanden"],
        ["Guardar"] = ["Save", "Salvar", "Enregistrer", "Speichern"],
        ["Instalar"] = ["Install", "Instalar", "Installer", "Installieren"],
        ["Instalando… (puede tardar un minuto)"] = ["Installing… (may take a minute)", "Instalando… (pode levar um minuto)", "Installation… (peut prendre une minute)", "Wird installiert… (kann eine Minute dauern)"],
        ["Más"] = ["More", "Mais", "Plus", "Mehr"],
        ["Nombre"] = ["Name", "Nome", "Nom", "Name"],
        ["Descripción (opcional)"] = ["Description (optional)", "Descrição (opcional)", "Description (facultatif)", "Beschreibung (optional)"],
        ["Preparando…"] = ["Preparing…", "Preparando…", "Préparation…", "Wird vorbereitet…"],
        ["Quitando…"] = ["Removing…", "Removendo…", "Suppression…", "Wird entfernt…"],
        ["Restaurar"] = ["Restore", "Restaurar", "Restaurer", "Wiederherstellen"],
        ["Restaurando…"] = ["Restoring…", "Restaurando…", "Restauration…", "Wird wiederhergestellt…"],
        ["Sitio oficial"] = ["Official site", "Site oficial", "Site officiel", "Offizielle Seite"],
        ["Tamaño"] = ["Size", "Tamanho", "Taille", "Größe"],
        ["Tema"] = ["Theme", "Tema", "Thème", "Design"],
        ["Usar"] = ["Use", "Usar", "Utiliser", "Verwenden"],
        ["Usar lo recomendado"] = ["Use the recommended setup", "Usar o recomendado", "Utiliser la recommandation", "Empfehlung verwenden"],
        ["Galería"] = ["Gallery", "Galeria", "Galerie", "Galerie"],
        ["Modo"] = ["Mode", "Modo", "Mode", "Modus"],
        ["Fuentes"] = ["Fonts", "Fontes", "Polices", "Schriftarten"],
        ["Atajos"] = ["Shortcuts", "Atalhos", "Raccourcis", "Verknüpfungen"],
        ["Distribución"] = ["Distribution", "Distribuição", "Distribution", "Distribution"],
        ["✓ Instalada"] = ["✓ Installed", "✓ Instalada", "✓ Installée", "✓ Installiert"],
        ["★ Recomendada para tu equipo"] = ["★ Recommended for your PC", "★ Recomendada para seu PC", "★ Recommandée pour votre PC", "★ Für deinen PC empfohlen"],
        ["Incluir en «Aplicar todo»"] = ["Include in “Apply all”", "Incluir em «Aplicar tudo»", "Inclure dans « Tout appliquer »", "In „Alles anwenden“ aufnehmen"],
        ["Windows te pedirá permiso de administrador…"] = ["Windows will ask for administrator permission…", "O Windows pedirá permissão de administrador…", "Windows va demander l'autorisation d'administrateur…", "Windows fragt nach Administratorrechten…"],

        // Bienvenida
        ["Te damos la bienvenida a WolfCore Engine"] = ["Welcome to WolfCore Engine", "Boas-vindas ao WolfCore Engine", "Bienvenue dans WolfCore Engine", "Willkommen bei WolfCore Engine"],
        ["Tu escritorio, a otro nivel"] = ["Your desktop, taken to the next level", "Sua área de trabalho, em outro nível", "Votre bureau, à un autre niveau", "Dein Desktop auf einem neuen Level"],
        ["Tu equipo"] = ["Your PC", "Seu PC", "Votre PC", "Dein PC"],
        ["Lo que ya tienes"] = ["What you already have", "O que você já tem", "Ce que vous avez déjà", "Was du schon hast"],
        ["Revisando procesador, memoria, gráfica, pantalla y disco… (solo lectura, no cambia nada)"] = ["Checking processor, memory, graphics, display and disk… (read-only, changes nothing)", "Verificando processador, memória, placa de vídeo, tela e disco… (somente leitura, não altera nada)", "Analyse du processeur, de la mémoire, de la carte graphique, de l'écran et du disque… (lecture seule, rien n'est modifié)", "Prozessor, Speicher, Grafik, Bildschirm und Festplatte werden geprüft… (nur lesen, nichts wird geändert)"],
        ["No se pudo leer el equipo. Puedes seguir igual: cada paso trae su opción recomendada."] = ["Couldn't read your PC. You can continue anyway: each step has a recommended option.", "Não foi possível ler o PC. Você pode continuar: cada passo tem uma opção recomendada.", "Impossible d'analyser le PC. Vous pouvez continuer : chaque étape a une option recommandée.", "Der PC konnte nicht gelesen werden. Du kannst trotzdem weitermachen: Jeder Schritt hat eine Empfehlung."],

        // Plantillas
        ["Elige una plantilla"] = ["Choose a template", "Escolha um modelo", "Choisissez un modèle", "Wähle eine Vorlage"],
        ["Elige una para ver qué incluye. Si prefieres decidir todo tú, pulsa Saltar."] = ["Pick one to see what it includes. If you'd rather decide everything yourself, press Skip.", "Escolha um para ver o que inclui. Se preferir decidir tudo, clique em Pular.", "Choisissez-en un pour voir ce qu'il contient. Pour tout décider vous-même, appuyez sur Passer.", "Wähle eine, um zu sehen, was sie enthält. Wenn du alles selbst entscheiden willst, klicke auf Überspringen."],
        ["Mis plantillas"] = ["My templates", "Meus modelos", "Mes modèles", "Meine Vorlagen"],
        ["Guardar lo elegido como plantilla"] = ["Save my choices as a template", "Salvar o escolhido como modelo", "Enregistrer mes choix comme modèle", "Auswahl als Vorlage speichern"],
        ["Los siguientes pasos ya vienen con tu plantilla. Pulsa Siguiente para revisarlos."] = ["The next steps already come with your template. Press Next to review them.", "Os próximos passos já vêm com seu modelo. Clique em Próximo para revisá-los.", "Les étapes suivantes sont déjà réglées par votre modèle. Appuyez sur Suivant pour les vérifier.", "Die nächsten Schritte sind bereits mit deiner Vorlage eingestellt. Klicke auf Weiter, um sie zu prüfen."],
        ["Aún no tienes plantillas propias. Elige una de arriba, ajusta los pasos a tu gusto y vuelve aquí para guardarla."] = ["You don't have your own templates yet. Pick one above, adjust the steps and come back here to save it.", "Você ainda não tem modelos próprios. Escolha um acima, ajuste os passos e volte aqui para salvá-lo.", "Vous n'avez pas encore de modèles. Choisissez-en un ci-dessus, ajustez les étapes et revenez ici pour l'enregistrer.", "Du hast noch keine eigenen Vorlagen. Wähle oben eine, passe die Schritte an und speichere sie hier."],

        // Fondos
        ["Fondos animados"] = ["Animated wallpapers", "Papéis de parede animados", "Fonds animés", "Animierte Hintergründe"],
        ["Fondo actual"] = ["Current wallpaper", "Papel de parede atual", "Fond actuel", "Aktueller Hintergrund"],
        ["Elegir otro fondo"] = ["Choose another wallpaper", "Escolher outro papel de parede", "Choisir un autre fond", "Anderen Hintergrund wählen"],
        ["Poner de fondo con Lively"] = ["Set as wallpaper with Lively", "Definir como fundo com o Lively", "Définir comme fond avec Lively", "Mit Lively als Hintergrund setzen"],
        ["Poniendo el fondo…"] = ["Setting the wallpaper…", "Definindo o papel de parede…", "Application du fond…", "Hintergrund wird gesetzt…"],
        ["Más fondos: anime, juegos, 4K"] = ["More wallpapers: anime, games, 4K", "Mais papéis de parede: anime, jogos, 4K", "Plus de fonds : anime, jeux, 4K", "Mehr Hintergründe: Anime, Spiele, 4K"],
        ["Falta Lively Wallpaper"] = ["Lively Wallpaper is missing", "Falta o Lively Wallpaper", "Lively Wallpaper est manquant", "Lively Wallpaper fehlt"],
        ["Nuevo fondo en Descargas"] = ["New wallpaper in Downloads", "Novo papel de parede em Downloads", "Nouveau fond dans Téléchargements", "Neuer Hintergrund in Downloads"],
        ["La descarga aún no terminó"] = ["The download hasn't finished yet", "O download ainda não terminou", "Le téléchargement n'est pas terminé", "Der Download ist noch nicht fertig"],
        ["Lively no pudo ponerlo"] = ["Lively couldn't set it", "O Lively não conseguiu aplicá-lo", "Lively n'a pas pu l'appliquer", "Lively konnte ihn nicht setzen"],
        ["Controla el fondo de Lively Wallpaper sin abrir su ventana."] = ["Control the Lively Wallpaper background without opening its window.", "Controle o fundo do Lively Wallpaper sem abrir a janela dele.", "Contrôlez le fond de Lively Wallpaper sans ouvrir sa fenêtre.", "Steuere den Lively-Hintergrund, ohne sein Fenster zu öffnen."],

        // Widgets
        ["Skins de Rainmeter"] = ["Rainmeter skins", "Skins do Rainmeter", "Skins Rainmeter", "Rainmeter-Skins"],
        ["Skins famosas"] = ["Famous skins", "Skins famosas", "Skins célèbres", "Bekannte Skins"],
        ["Instalar skin"] = ["Install skin", "Instalar skin", "Installer le skin", "Skin installieren"],
        ["Instalando skin…"] = ["Installing skin…", "Instalando skin…", "Installation du skin…", "Skin wird installiert…"],
        ["Instalar también sus plugins"] = ["Also install its plugins", "Instalar também seus plugins", "Installer aussi ses plugins", "Auch die Plugins installieren"],
        ["Elegir archivo .rmskin…"] = ["Choose .rmskin file…", "Escolher arquivo .rmskin…", "Choisir un fichier .rmskin…", ".rmskin-Datei wählen…"],
        ["¿Bajaste una skin de otro sitio?"] = ["Downloaded a skin from another site?", "Baixou uma skin de outro site?", "Vous avez téléchargé un skin ailleurs ?", "Einen Skin woanders heruntergeladen?"],
        ["Nueva skin en Descargas"] = ["New skin in Downloads", "Nova skin em Downloads", "Nouveau skin dans Téléchargements", "Neuer Skin in Downloads"],
        ["No se pudo instalar Rainmeter"] = ["Couldn't install Rainmeter", "Não foi possível instalar o Rainmeter", "Impossible d'installer Rainmeter", "Rainmeter konnte nicht installiert werden"],
        ["No se pudo instalar la skin"] = ["Couldn't install the skin", "Não foi possível instalar a skin", "Impossible d'installer le skin", "Skin konnte nicht installiert werden"],
        ["Enciende o apaga cada widget. Los cambios se ven al momento en tu escritorio."] = ["Turn each widget on or off. Changes show up on your desktop right away.", "Ligue ou desligue cada widget. As mudanças aparecem na hora na área de trabalho.", "Activez ou désactivez chaque widget. Les changements s'affichent aussitôt sur le bureau.", "Schalte jedes Widget ein oder aus. Änderungen erscheinen sofort auf dem Desktop."],
        ["Aún no hay skins. Instálalas en el paso Widgets."] = ["No skins yet. Install them in the Widgets step.", "Ainda não há skins. Instale-as no passo Widgets.", "Pas encore de skins. Installez-les à l'étape Widgets.", "Noch keine Skins. Installiere sie im Schritt Widgets."],

        // Barra y ventanas
        ["Estilos para Windows con un clic"] = ["One-click Windows styles", "Estilos para o Windows com um clique", "Styles Windows en un clic", "Windows-Stile mit einem Klick"],
        ["Instalar Windhawk 2.0"] = ["Install Windhawk 2.0", "Instalar Windhawk 2.0", "Installer Windhawk 2.0", "Windhawk 2.0 installieren"],
        ["Comprobando Windhawk…"] = ["Checking Windhawk…", "Verificando o Windhawk…", "Vérification de Windhawk…", "Windhawk wird geprüft…"],
        ["Descargando Windhawk…"] = ["Downloading Windhawk…", "Baixando o Windhawk…", "Téléchargement de Windhawk…", "Windhawk wird heruntergeladen…"],
        ["Más mods"] = ["More mods", "Mais mods", "Plus de mods", "Mehr Mods"],
        ["Ver capturas en su página"] = ["See screenshots on its page", "Ver capturas na página", "Voir les captures sur sa page", "Screenshots auf der Seite ansehen"],

        // Cursores
        ["Importar cursores…"] = ["Import cursors…", "Importar cursores…", "Importer des curseurs…", "Mauszeiger importieren…"],
        ["Importar una carpeta…"] = ["Import a folder…", "Importar uma pasta…", "Importer un dossier…", "Ordner importieren…"],
        ["Más cursores"] = ["More cursors", "Mais cursores", "Plus de curseurs", "Mehr Mauszeiger"],
        ["Poner los cursores de Windows"] = ["Use the Windows cursors", "Usar os cursores do Windows", "Remettre les curseurs Windows", "Windows-Mauszeiger verwenden"],
        ["Volver a mis cursores de antes"] = ["Go back to my previous cursors", "Voltar aos cursores anteriores", "Revenir à mes anciens curseurs", "Zu meinen vorherigen Mauszeigern zurück"],

        // Terminal
        ["Abrir la terminal"] = ["Open the terminal", "Abrir o terminal", "Ouvrir le terminal", "Terminal öffnen"],
        ["Efecto acrílico (vidrio) en la terminal"] = ["Acrylic (glass) effect in the terminal", "Efeito acrílico (vidro) no terminal", "Effet acrylique (verre) dans le terminal", "Acryl-(Glas-)Effekt im Terminal"],
        ["PowerShell 7 como terminal por defecto"] = ["PowerShell 7 as the default terminal", "PowerShell 7 como terminal padrão", "PowerShell 7 comme terminal par défaut", "PowerShell 7 als Standardterminal"],
        ["Oh My Posh: prompt con colores, git y hora"] = ["Oh My Posh: colorful prompt with git and time", "Oh My Posh: prompt colorido com git e hora", "Oh My Posh : invite colorée avec git et l'heure", "Oh My Posh: farbiger Prompt mit Git und Uhrzeit"],
        ["Iconos de carpetas y archivos al listar (Terminal-Icons)"] = ["Folder and file icons when listing (Terminal-Icons)", "Ícones de pastas e arquivos ao listar (Terminal-Icons)", "Icônes de dossiers et fichiers en liste (Terminal-Icons)", "Ordner- und Dateisymbole beim Auflisten (Terminal-Icons)"],
        ["Autocompletar con el historial mientras escribes"] = ["Autocomplete from history as you type", "Autocompletar com o histórico enquanto digita", "Saisie semi-automatique depuis l'historique", "Autovervollständigung aus dem Verlauf beim Tippen"],
        ["Comandos al estilo Linux (ll, touch, which, grep)"] = ["Linux-style commands (ll, touch, which, grep)", "Comandos no estilo Linux (ll, touch, which, grep)", "Commandes de style Linux (ll, touch, which, grep)", "Linux-Befehle (ll, touch, which, grep)"],
        ["Logo ASCII y datos del equipo al abrir (fastfetch)"] = ["ASCII logo and PC info on open (fastfetch)", "Logo ASCII e dados do PC ao abrir (fastfetch)", "Logo ASCII et infos du PC à l'ouverture (fastfetch)", "ASCII-Logo und PC-Infos beim Öffnen (fastfetch)"],
        ["Windows Terminal (instalar o actualizar)"] = ["Windows Terminal (install or update)", "Windows Terminal (instalar ou atualizar)", "Windows Terminal (installer ou mettre à jour)", "Windows Terminal (installieren oder aktualisieren)"],
        ["Fuente de la terminal"] = ["Terminal font", "Fonte do terminal", "Police du terminal", "Terminal-Schriftart"],
        ["Instalar y usar la fuente elegida en la terminal"] = ["Install and use the chosen font in the terminal", "Instalar e usar a fonte escolhida no terminal", "Installer et utiliser la police choisie dans le terminal", "Gewählte Schriftart installieren und im Terminal verwenden"],
        ["Usar en la terminal"] = ["Use in the terminal", "Usar no terminal", "Utiliser dans le terminal", "Im Terminal verwenden"],
        ["Tema de Oh My Posh"] = ["Oh My Posh theme", "Tema do Oh My Posh", "Thème Oh My Posh", "Oh-My-Posh-Design"],
        ["Opacidad del fondo"] = ["Background opacity", "Opacidade do fundo", "Opacité du fond", "Hintergrunddeckkraft"],

        // Sandbox y Linux
        ["WSL: Linux de verdad dentro de Windows"] = ["WSL: real Linux inside Windows", "WSL: Linux de verdade dentro do Windows", "WSL : un vrai Linux dans Windows", "WSL: echtes Linux in Windows"],
        ["Windows Sandbox: entorno de pruebas aislado para programas y juegos"] = ["Windows Sandbox: isolated test environment for programs and games", "Windows Sandbox: ambiente de testes isolado para programas e jogos", "Windows Sandbox : environnement de test isolé pour programmes et jeux", "Windows Sandbox: isolierte Testumgebung für Programme und Spiele"],
        ["Abrir Windows Sandbox"] = ["Open Windows Sandbox", "Abrir o Windows Sandbox", "Ouvrir Windows Sandbox", "Windows Sandbox öffnen"],
        ["Activar Windows Sandbox"] = ["Turn on Windows Sandbox", "Ativar o Windows Sandbox", "Activer Windows Sandbox", "Windows Sandbox aktivieren"],
        ["Abrir Ubuntu"] = ["Open Ubuntu", "Abrir o Ubuntu", "Ouvrir Ubuntu", "Ubuntu öffnen"],
        ["Abrir Características de Windows"] = ["Open Windows Features", "Abrir Recursos do Windows", "Ouvrir Fonctionnalités de Windows", "Windows-Features öffnen"],
        ["Instalar WSL y Ubuntu"] = ["Install WSL and Ubuntu", "Instalar WSL e Ubuntu", "Installer WSL et Ubuntu", "WSL und Ubuntu installieren"],
        ["Instalar herramientas"] = ["Install tools", "Instalar ferramentas", "Installer les outils", "Tools installieren"],
        ["Herramientas vistosas para Linux"] = ["Eye-catching Linux tools", "Ferramentas vistosas para Linux", "Outils Linux élégants", "Auffällige Linux-Tools"],
        ["Aspecto de la terminal de Linux"] = ["Linux terminal look", "Aparência do terminal Linux", "Apparence du terminal Linux", "Aussehen des Linux-Terminals"],
        ["Mostrar el logo (fastfetch) al abrir Linux"] = ["Show the logo (fastfetch) when opening Linux", "Mostrar o logo (fastfetch) ao abrir o Linux", "Afficher le logo (fastfetch) à l'ouverture de Linux", "Logo (fastfetch) beim Öffnen von Linux zeigen"],
        ["Pasar a Windows Pro"] = ["Upgrade to Windows Pro", "Mudar para o Windows Pro", "Passer à Windows Pro", "Auf Windows Pro wechseln"],
        ["Pasar de Windows Home a Pro"] = ["Upgrade from Windows Home to Pro", "Mudar do Windows Home para o Pro", "Passer de Windows Famille à Pro", "Von Windows Home auf Pro wechseln"],
        ["Clave de producto de Windows Pro"] = ["Windows Pro product key", "Chave do produto do Windows Pro", "Clé de produit Windows Pro", "Windows-Pro-Produktschlüssel"],
        ["Tengo una clave de Windows Pro (la que compré)"] = ["I have a Windows Pro key (one I bought)", "Tenho uma chave do Windows Pro (comprada)", "J'ai une clé Windows Pro (achetée)", "Ich habe einen Windows-Pro-Schlüssel (gekauft)"],
        ["Comprobando la activación…"] = ["Checking activation…", "Verificando a ativação…", "Vérification de l'activation…", "Aktivierung wird geprüft…"],
        ["No se pudo comprobar la activación."] = ["Couldn't check activation.", "Não foi possível verificar a ativação.", "Impossible de vérifier l'activation.", "Aktivierung konnte nicht geprüft werden."],
        ["Sin comprobar."] = ["Not checked.", "Não verificado.", "Non vérifié.", "Nicht geprüft."],

        // Windows y detalles
        ["Modo oscuro en Windows y en las apps"] = ["Dark mode in Windows and apps", "Modo escuro no Windows e nos apps", "Mode sombre dans Windows et les apps", "Dunkelmodus in Windows und Apps"],
        ["Efectos de transparencia"] = ["Transparency effects", "Efeitos de transparência", "Effets de transparence", "Transparenzeffekte"],
        ["Color de acento tomado del fondo de pantalla"] = ["Accent color taken from the wallpaper", "Cor de destaque a partir do papel de parede", "Couleur d'accentuation tirée du fond d'écran", "Akzentfarbe aus dem Hintergrundbild"],
        ["Color de acento en Inicio y la barra de tareas"] = ["Accent color on Start and the taskbar", "Cor de destaque no Iniciar e na barra de tarefas", "Couleur d'accentuation sur Démarrer et la barre des tâches", "Akzentfarbe in Start und Taskleiste"],
        ["Barra de tareas transparente (instala TranslucentTB)"] = ["Transparent taskbar (installs TranslucentTB)", "Barra de tarefas transparente (instala o TranslucentTB)", "Barre des tâches transparente (installe TranslucentTB)", "Transparente Taskleiste (installiert TranslucentTB)"],
        ["Deshacer cambios de Windows"] = ["Undo Windows changes", "Desfazer alterações do Windows", "Annuler les modifications de Windows", "Windows-Änderungen rückgängig machen"],

        // Resumen y Mis programas
        ["Crear un punto ahora"] = ["Create a point now", "Criar um ponto agora", "Créer un point maintenant", "Jetzt einen Punkt erstellen"],
        ["Aún no hay puntos: se crea uno solo al pulsar «Aplicar todo»."] = ["No points yet: one is created when you press “Apply all”.", "Ainda não há pontos: um é criado ao clicar em «Aplicar tudo».", "Aucun point : un point est créé en appuyant sur « Tout appliquer ».", "Noch keine Punkte: Einer wird bei „Alles anwenden“ erstellt."],
        ["Al restaurar, quitar los estilos de Windows (Windhawk) que no tenías"] = ["When restoring, remove Windows styles (Windhawk) you didn't have", "Ao restaurar, remover os estilos do Windows (Windhawk) que você não tinha", "À la restauration, retirer les styles Windows (Windhawk) que vous n'aviez pas", "Beim Wiederherstellen Windows-Stile (Windhawk) entfernen, die du nicht hattest"],
        ["Al restaurar, desinstalar también los programas que instaló WolfCore y no tenías"] = ["When restoring, also uninstall programs WolfCore installed that you didn't have", "Ao restaurar, desinstalar também os programas que o WolfCore instalou", "À la restauration, désinstaller aussi les programmes installés par WolfCore", "Beim Wiederherstellen auch von WolfCore installierte Programme deinstallieren"],

        // Apariencia
        ["Apariencia de WolfCore Engine"] = ["WolfCore Engine appearance", "Aparência do WolfCore Engine", "Apparence de WolfCore Engine", "Darstellung von WolfCore Engine"],
        ["Material de la ventana"] = ["Window material", "Material da janela", "Matériau de la fenêtre", "Fenstermaterial"],
        ["Intensidad del degradado"] = ["Gradient intensity", "Intensidade do degradê", "Intensité du dégradé", "Verlaufsintensität"],
        ["Cambiar el tema al elegir una plantilla (cada tipo de usuario trae el suyo)"] = ["Change the theme when choosing a template (each user type has its own)", "Mudar o tema ao escolher um modelo (cada tipo de usuário tem o seu)", "Changer de thème en choisissant un modèle (chaque profil a le sien)", "Design beim Wählen einer Vorlage ändern (jeder Nutzertyp hat seins)"],
        ["Del sistema"] = ["System", "Do sistema", "Du système", "System"],
        ["Acento de Windows"] = ["Windows accent", "Destaque do Windows", "Accent Windows", "Windows-Akzent"],
        ["Como Windows"] = ["Like Windows", "Como o Windows", "Comme Windows", "Wie Windows"],
        ["Claro"] = ["Light", "Claro", "Clair", "Hell"],
        ["Oscuro"] = ["Dark", "Escuro", "Sombre", "Dunkel"],
        ["Mica intensa"] = ["Mica Alt", "Mica intensa", "Mica intense", "Mica Alt"],
        ["Acrílico (vidrio)"] = ["Acrylic (glass)", "Acrílico (vidro)", "Acrylique (verre)", "Acryl (Glas)"],
        ["Las paletas más usadas en editores y terminales."] = ["The most used palettes in editors and terminals.", "As paletas mais usadas em editores e terminais.", "Les palettes les plus utilisées dans les éditeurs et terminaux.", "Die beliebtesten Paletten in Editoren und Terminals."],
        ["Degradados pensados para cada plantilla: gamer, programador, estudiante, creativo y más."] = ["Gradients designed for each template: gamer, developer, student, creative and more.", "Degradês pensados para cada modelo: gamer, programador, estudante, criativo e mais.", "Dégradés pensés pour chaque modèle : gamer, développeur, étudiant, créatif et plus.", "Verläufe für jede Vorlage: Gamer, Entwickler, Student, Kreative und mehr."],
        ["Idioma"] = ["Language", "Idioma", "Langue", "Sprache"],
        ["Idioma de la app"] = ["App language", "Idioma do app", "Langue de l'app", "App-Sprache"],
        ["El idioma de Windows es el sugerido. Los textos que aún no están traducidos se muestran en español."] = ["Your Windows language is the suggested one. Texts not yet translated are shown in Spanish.", "O idioma do Windows é o sugerido. Os textos ainda não traduzidos aparecem em espanhol.", "La langue de Windows est suggérée. Les textes pas encore traduits restent en espagnol.", "Die Windows-Sprache wird vorgeschlagen. Noch nicht übersetzte Texte bleiben auf Spanisch."],
        ["Llevar tu configuración a otro equipo"] = ["Take your setup to another PC", "Levar sua configuração para outro PC", "Emporter votre configuration sur un autre PC", "Deine Einstellungen auf einen anderen PC mitnehmen"],
        ["Exporta todo lo que elegiste (plantilla, fondo, barra, widgets, cursores, terminal, Linux, Windows, apariencia y tus plantillas) a un archivo. En el otro equipo, impórtalo y pulsa «Aplicar todo»."] = ["Export everything you chose (template, wallpaper, taskbar, widgets, cursors, terminal, Linux, Windows, appearance and your templates) to a file. On the other PC, import it and press “Apply all”.", "Exporte tudo o que escolheu (modelo, fundo, barra, widgets, cursores, terminal, Linux, Windows, aparência e seus modelos) para um arquivo. No outro PC, importe e clique em «Aplicar tudo».", "Exportez tous vos choix (modèle, fond, barre, widgets, curseurs, terminal, Linux, Windows, apparence et vos modèles) dans un fichier. Sur l'autre PC, importez-le et appuyez sur « Tout appliquer ».", "Exportiere alles, was du gewählt hast (Vorlage, Hintergrund, Taskleiste, Widgets, Mauszeiger, Terminal, Linux, Windows, Darstellung und deine Vorlagen), in eine Datei. Auf dem anderen PC importieren und „Alles anwenden“ klicken."],
        ["Exportar configuración completa…"] = ["Export full setup…", "Exportar configuração completa…", "Exporter toute la configuration…", "Gesamte Konfiguration exportieren…"],
        ["Importar configuración…"] = ["Import setup…", "Importar configuração…", "Importer une configuration…", "Konfiguration importieren…"],
        ["Configuración de WolfCore Engine"] = ["WolfCore Engine setup", "Configuração do WolfCore Engine", "Configuration WolfCore Engine", "WolfCore-Engine-Konfiguration"],
        ["Exportado en"] = ["Exported to", "Exportado em", "Exporté dans", "Exportiert nach"],
        ["No se pudo exportar:"] = ["Couldn't export:", "Não foi possível exportar:", "Impossible d'exporter :", "Export fehlgeschlagen:"],
        ["No se pudo importar"] = ["Couldn't import", "Não foi possível importar", "Impossible d'importer", "Import fehlgeschlagen"],
        ["El archivo no trae esta parte:"] = ["The file doesn't include this part:", "O arquivo não traz esta parte:", "Le fichier ne contient pas cette partie :", "Die Datei enthält diesen Teil nicht:"],
        ["El archivo no traía nada que se pueda usar en este equipo."] = ["The file had nothing that can be used on this PC.", "O arquivo não tinha nada utilizável neste PC.", "Le fichier ne contenait rien d'utilisable sur ce PC.", "Die Datei enthielt nichts, was auf diesem PC nutzbar ist."],
        ["Importado:"] = ["Imported:", "Importado:", "Importé :", "Importiert:"],
        ["Revísalo y pulsa «Aplicar todo» para ponerlo."] = ["Review it and press “Apply all” to set it up.", "Revise e clique em «Aplicar tudo» para aplicar.", "Vérifiez puis appuyez sur « Tout appliquer ».", "Prüfe es und klicke auf „Alles anwenden“."],
        ["toda la configuración"] = ["the whole setup", "toda a configuração", "toute la configuration", "die gesamte Konfiguration"],
        ["Importar desde un archivo:"] = ["Import from a file:", "Importar de um arquivo:", "Importer depuis un fichier :", "Aus Datei importieren:"],
        ["Exportar a un archivo:"] = ["Export to a file:", "Exportar para um arquivo:", "Exporter vers un fichier :", "In Datei exportieren:"],
        ["plantilla"] = ["template", "modelo", "modèle", "Vorlage"],
        ["fondo"] = ["wallpaper", "papel de parede", "fond d'écran", "Hintergrund"],
        ["barra y ventanas"] = ["taskbar and windows", "barra e janelas", "barre et fenêtres", "Taskleiste und Fenster"],
        ["widgets"] = ["widgets", "widgets", "widgets", "Widgets"],
        ["cursores"] = ["cursors", "cursores", "curseurs", "Mauszeiger"],
        ["terminal"] = ["terminal", "terminal", "terminal", "Terminal"],
        ["apariencia de la app"] = ["app appearance", "aparência do app", "apparence de l'app", "App-Darstellung"],
        ["plantillas propias"] = ["your templates", "modelos próprios", "vos modèles", "eigene Vorlagen"],
    };
}
