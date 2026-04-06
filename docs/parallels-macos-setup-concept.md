# Parallels + macOS Dual-Workflow Konzept
## Paledo / SpoolManApp Entwicklungsumgebung

---

## 1. Ziel & Problemstellung

**Kernsituation:**
- **Paledo** hat tiefe Windows-Abhängigkeiten (WinForms/WPF, COM, Registry, Windows-APIs) → Visual Studio auf Windows zwingend
- **macOS** ist produktiver für: Office 365, Teams, VS Code, AI/MCP-Toolchain, Claude Code
- **Parallels Desktop** bridget beide Welten nahtlos auf einem Gerät

**Ziel:** Einen reibungslosen Workflow etablieren, bei dem beide Umgebungen optimal genutzt werden ohne ständiges Wechseln zu verlieren.

---

## 2. Architektur-Übersicht

```mermaid
graph TB
    subgraph MAC["macOS Host (primärer Desktop)"]
        direction TB
        VS[VS Code + Claude Code\nAI / MCP Entwicklung]
        OFF[Office 365\nWord / Excel / Outlook]
        TEAMS[Microsoft Teams\nKommunikation]
        GIT_MAC[Git Client\nSourceTree / CLI]
        CLAUDE[Claude API\nMCP Server lokal]
    end

    subgraph PAR["Parallels Windows VM"]
        direction TB
        VSTUDIO[Visual Studio 2022\nPaledo Hauptentwicklung]
        VSTEST[Test Runner\nxUnit / NUnit]
        BUILD[MSBuild\nCI-Build lokal]
        GIT_WIN[Git CLI / Windows]
        DB[SQL Server\nLokal Dev-DB]
    end

    subgraph SHARED["Gemeinsame Ressourcen (Shared)"]
        direction LR
        SDIR[Shared Folder\n~/Developer/Paledo]
        GDIR[Git Repository\ngit remote origin]
        CLIP[Shared Clipboard\nParallels Coherence]
    end

    MAC <-->|Parallels Coherence Mode| PAR
    MAC <-->|Shared Folders| SHARED
    PAR <-->|Shared Folders| SHARED
    GIT_MAC <-->|push/pull| GDIR
    GIT_WIN <-->|push/pull| GDIR
```

---

## 3. Parallels Konfiguration (kritische Settings)

### 3.1 Coherence Mode
```
Parallels → VM Settings → Options → Full Screen
→ "Use Coherence" aktivieren

Effekt:
- Windows-Apps erscheinen als native macOS-Fenster
- Visual Studio im macOS Dock pinnbar
- Kein VM-Fenster-Overhead
```

### 3.2 Shared Folders
```
Parallels → VM Settings → Options → Sharing

Empfohlene Shares:
┌─────────────────────────────────────────────────────────┐
│ macOS Pfad              │ Windows Pfad                  │
├─────────────────────────┼───────────────────────────────┤
│ ~/Developer             │ Z:\Developer                  │
│ ~/Documents             │ \\Mac\Documents               │
│ ~/Downloads             │ \\Mac\Downloads               │
└─────────────────────────┴───────────────────────────────┘

WICHTIG: Git-Repos IMMER auf macOS-Seite ablegen
→ Z:\Developer\Paledo in VS = ~/Developer/Paledo auf Mac
```

### 3.3 Netzwerk-Setup
```
Parallels Netzwerk: "Shared Network (NAT)"

macOS-Host ist erreichbar aus VM via:
→ 10.211.55.2 (Standard Parallels Gateway)
→ oder via Hostname: mac.local

Nützlich für:
- MCP Server auf macOS → VS Extension in Windows ruft an
- Lokale API-Endpunkte testen
```

### 3.4 Performance-Tuning
```
VM Settings → Hardware:
- CPUs: 6-8 Kerne (bei M3/M4 Mac: 8+)
- RAM: 12-16 GB (Paledo + SQL Server braucht Luft)
- Graphics: 2 GB VRAM
- Disk: NVMe-optimiert, Balloon Memory AUS

Parallels Optimization:
→ "Faster Virtual Machine" Modus (nicht "Better Battery")
```

---

## 4. Git-Workflow: Beide Welten

```mermaid
sequenceDiagram
    participant MAC as macOS\n(VS Code / Claude)
    participant GIT as Git Repo\n(~/Developer/Paledo)
    participant WIN as Windows VM\n(Visual Studio)

    Note over GIT: Repo liegt auf macOS Dateisystem\nWindows greift via Shared Folder zu

    MAC->>GIT: git commit (AI-generierter Code)
    MAC->>GIT: git push origin feature-branch

    WIN->>GIT: git pull (via Z:\Developer\Paledo)
    WIN->>WIN: Build + Test in Visual Studio
    WIN->>GIT: git commit (Windows-spezifische Fixes)

    GIT->>MAC: git pull → Review in VS Code
    MAC->>MAC: Claude Code Review / MCP-Calls
```

**Goldene Regel:** Repo liegt **immer** auf macOS (`~/Developer/`).  
Windows greift nur via Shared Folder zu — niemals in der VM speichern.

---

## 5. Arbeitsaufteilung: Was wo

```mermaid
mindmap
  root((Entwicklung))
    macOS
      AI & MCP
        Claude Code CLI
        MCP Server lokal
        Prompt Engineering
        Tool-Integration
      SpoolManApp
        Avalonia UI
        Cross-Platform Code
        Tests ohne Win-Deps
      Kommunikation
        Teams
        Outlook
        Confluence
      Code Review
        VS Code
        Git History
        PR-Reviews
    Windows VM
      Paledo Core
        Visual Studio 2022
        WinForms/WPF Komponenten
        COM-Interop
        Registry-Zugriffe
      Datenbank
        SQL Server Dev
        SSMS
        Migrations
      Windows-Tests
        Windows-spezifische Unit Tests
        Integration Tests
        MSBuild CI-Simulation
```

---

## 6. VS Code ↔ Visual Studio Brücke

### 6.1 Remote Development (optional)
```
VS Code auf macOS kann direkt in Windows-VM entwickeln:

Extension: "Remote - SSH"
→ SSH-Server in Windows-VM aktivieren
→ VS Code verbindet zu 10.211.55.x:22

Vorteil: IntelliSense auf Windows-Codebase ohne VM-Fenster
```

### 6.2 Gemeinsame EditorConfig
```ini
# .editorconfig im Repo-Root
# Gilt für VS Code (macOS) UND Visual Studio (Windows)

root = true

[*.cs]
indent_style = space
indent_size = 4
end_of_line = lf          # macOS-Standard, Git normalisiert
charset = utf-8-bom
trim_trailing_whitespace = true
insert_final_newline = true
```

### 6.3 Git Line Endings (kritisch!)
```bash
# In der Windows-VM einmalig setzen:
git config --global core.autocrlf input

# Auf macOS:
git config --global core.autocrlf input

# .gitattributes im Repo:
* text=auto eol=lf
*.cs text eol=lf
*.sln text eol=lf
*.csproj text eol=lf
```

---

## 7. MCP-Integration: macOS → Windows

```mermaid
graph LR
    subgraph MAC["macOS"]
        CC[Claude Code\nCLI]
        MCP_S[MCP Server\nlocalhost:3000]
        VSC[VS Code]
    end

    subgraph WIN["Windows VM"]
        VS[Visual Studio]
        MCP_C[MCP Client\nin VS Extension]
        BUILD_OUT[Build Output\nZ:\Dev\Paledo\bin]
    end

    CC -->|MCP Protocol| MCP_S
    VSC -->|MCP Protocol| MCP_S
    MCP_S -->|HTTP 10.211.55.2:3000| MCP_C
    MCP_C -->|Trigger Build/Test| VS
    BUILD_OUT -->|Shared Folder| MAC
```

**Anwendungsfall:**  
Claude Code auf macOS kann per MCP einen Build in Visual Studio anstoßen und die Ergebnisse direkt lesen — ohne die VM manuell zu bedienen.

---

## 8. Parallels Automation & Shortcuts

### 8.1 Keyboard Shortcuts (empfohlen)
```
Parallels → Preferences → Shortcuts:

macOS → Windows weiterleiten:
- ⌘+S  → Ctrl+S  (Speichern in VS)
- ⌘+Z  → Ctrl+Z  (Undo in VS)
- ⌘+F  → Ctrl+F  (Suchen)

Globale Shortcuts:
- ⌥+Space → Parallels Control Center
- ⌘+⌥+P   → Coherence Mode toggle
```

### 8.2 Parallels Snapshots als Dev-Checkpoints
```
Snapshot-Strategie für Paledo-Entwicklung:

[Clean Base]         ← Monatlich: saubere Windows-Basis
    └── [Dev Tools]  ← VS 2022 + SQL Server installiert
            └── [Sprint N Start]  ← Vor jedem Sprint
                    └── [Feature Work]  ← Arbeitssnapshot
```

### 8.3 Bash-Alias auf macOS (in ~/.zshrc)
```bash
# Parallels VM steuern
alias vm-start="prlctl start 'Windows 11'"
alias vm-stop="prlctl stop 'Windows 11' --kill"
alias vm-snap="prlctl snapshot 'Windows 11' --name"
alias vm-status="prlctl status 'Windows 11'"

# Direkt in VM ausführen
alias win-build="prlctl exec 'Windows 11' -- powershell -Command"

# Beispiel: Build triggern von macOS aus
# win-build "cd Z:\\Dev\\Paledo; dotnet build Paledo.sln"
```

---

## 9. Dateisystem-Layout (empfohlen)

```
~/Developer/
├── Paledo/                    ← Haupt-Repo (Win-abhängig)
│   ├── .gitattributes
│   ├── Paledo.sln
│   └── src/
├── SpoolManApp/               ← Cross-Platform (Claude Code)
│   └── ...
├── mcp-servers/               ← Lokale MCP Server
│   ├── paledo-build-server/
│   └── ...
└── shared-tools/
    ├── scripts/
    │   ├── sync-db.sh
    │   └── build-and-test.sh
    └── configs/
        ├── .editorconfig
        └── global.gitconfig
```

---

## 10. Empfohlener Tagesablauf

```mermaid
gantt
    title Typischer Entwicklertag
    dateFormat HH:mm
    axisFormat %H:%M

    section macOS (Vordergrund)
    Mails / Teams lesen          :08:00, 30m
    Sprint Planning / Tickets    :08:30, 30m
    Claude Code - AI Features    :09:00, 2h
    Code Review in VS Code       :14:00, 1h
    Dokumentation / Confluence   :16:30, 1h

    section Parallels (Hintergrund/Vordergrund wechselnd)
    VM starten                   :08:45, 15m
    Paledo Build & Analyse       :09:00, 1h
    Visual Studio - Core Dev     :11:00, 2h
    Testing in Windows           :13:00, 1h
    Bugfixes Windows-spezifisch  :15:00, 2h
```

---

## 11. Nächste Schritte (Implementierung)

- [ ] Parallels Shared Folder konfigurieren (`~/Developer` als Share)
- [ ] `.gitattributes` und `.editorconfig` in Paledo-Repo commiten
- [ ] Git line-ending Config in Windows-VM setzen
- [ ] Bash-Aliases in `~/.zshrc` eintragen
- [ ] Snapshot-Strategie für Windows-VM einrichten
- [ ] MCP-Server Skeleton für Build-Automation aufsetzen
- [ ] VS Code Remote-SSH zu Windows-VM testen (optional)
- [ ] Keyboard-Shortcuts in Parallels konfigurieren

---

*Konzept generiert für: Paledo / SpoolManApp Entwicklung mit Parallels Desktop auf macOS*  
*Branch: claude/parallels-macos-setup-W96Ea*
