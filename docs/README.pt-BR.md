# OpenRGB Accent Sync - versão 1.0

## O que é
Muda a cor dos LEDs do seu setup (via OpenRGB) para a cor de destaque do Windows.
Quando você troca o wallpaper e o Windows muda a cor de destaque, os LEDs acompanham.

## Recursos
- Aplicativo nativo (OpenRGB-Accent-Sync.exe), leve, sem PowerShell por trás.
- Segue o idioma do Windows: português, inglês ou espanhol (outros idiomas usam inglês).
  Para forçar um idioma, edite "Language" em config.json (auto, pt, en ou es).
- Interface escura que acompanha a cor de destaque, com a cor atual em evidência.
- Ícone na bandeja do sistema (anel de cores com a cor atual no centro).
  Clique abre a janela; clique direito: Abrir, Sincronizar agora, Pausar/Retomar, Efeito e Sair.
- Efeitos: Estático, Onda e Respiração, com velocidade ajustável.
- Transição suave ao trocar a cor, com duração ajustável (0 a 5 s).
- Iniciar com o Windows e iniciar minimizado na bandeja.

## Instalação
1. Extraia o ZIP e execute Instalar.bat.
2. O instalador encontra (ou baixa) o OpenRGB, compila o programa com o compilador C# que já vem no
   Windows (nada é instalado) e cria os atalhos na Área de Trabalho e no Menu Iniciar.
3. As configurações anteriores são mantidas ao atualizar.

## Só gerar o .exe
Execute Gerar-EXE.bat. O arquivo OpenRGB-Accent-Sync.exe é criado na mesma pasta.

## Como os efeitos funcionam
- Estático: --mode static --color em todos os dispositivos.
- Onda e Respiração: usa o modo nativo do hardware (lido com --list-devices) com a cor de destaque.
  Dispositivos sem esse modo ficam em estático com a mesma cor.
- O sync.log registra os dispositivos/modos detectados e os comandos usados.

## Bandeja
Fechar a janela (X) ou "Ir para a bandeja" mantém o programa ativo perto do relógio. Para encerrar, use Sair no menu do ícone.

## Segurança
- O OpenRGB portátil é baixado só de codeberg.org (release oficial ligada ao site openrgb.org).
- Nenhum instalador externo é executado. O código-fonte do programa (OpenRGB-Accent-Sync.cs) vai junto e é compilado localmente.

## Arquivos
Pasta: %LOCALAPPDATA%\OpenRGBAccentSync (OpenRGB-Accent-Sync.exe, config.json, sync.log, install.log)

## Desinstalação
Execute Desinstalar.bat. Remove o programa, os atalhos e a inicialização automática; o OpenRGB não é desinstalado.

## Requisitos
Windows 10/11 64-bit com .NET Framework 4.x (já incluso). Internet só se for baixar o OpenRGB.

---

English version: [README.md](../README.md)
