# Textos do instalador / Installer texts / Textos del instalador (pt, en, es).
# O idioma segue o do Windows; "Language" no config.json (pt|en|es) força outro idioma.
$script:LangCode = 'en'
try {
    $pref = 'auto'
    $cfgFile = Join-Path $env:LOCALAPPDATA 'OpenRGBAccentSync\config.json'
    if (Test-Path -LiteralPath $cfgFile) {
        $c = Get-Content -LiteralPath $cfgFile -Raw | ConvertFrom-Json
        if ($c.Language) { $pref = [string]$c.Language }
    }
    $code = if ($pref -and $pref -ne 'auto') { $pref } else { (Get-UICulture).TwoLetterISOLanguageName }
    if (@('pt', 'en', 'es') -contains $code.ToLowerInvariant()) { $script:LangCode = $code.ToLowerInvariant() }
} catch {}

$script:Strings = @{
    'choice_q' = @('Como deseja obter o OpenRGB?', 'How do you want to get OpenRGB?', '¿Cómo desea obtener OpenRGB?')
    'choice_need' = @('O OpenRGB é necessário para controlar a iluminação dos seus periféricos.', 'OpenRGB is required to control the lighting of your devices.', 'OpenRGB es necesario para controlar la iluminación de sus periféricos.')
    'choice_download' = @('Baixar versão portátil oficial', 'Download the official portable version', 'Descargar la versión portátil oficial')
    'choice_have' = @('Já tenho o OpenRGB — localizar OpenRGB.exe', 'I already have OpenRGB — locate OpenRGB.exe', 'Ya tengo OpenRGB — buscar OpenRGB.exe')
    'cancel' = @('Cancelar', 'Cancel', 'Cancelar')
    'log_api' = @('Consultando API oficial: {0}', 'Querying official API: {0}', 'Consultando la API oficial: {0}')
    'err_noasset' = @('A API respondeu, mas não encontrei o ZIP portátil Windows x64.', 'The API replied, but the Windows x64 portable ZIP was not found.', 'La API respondió, pero no se encontró el ZIP portátil de Windows x64.')
    'log_apidown' = @('API Codeberg indisponível: {0}', 'Codeberg API unavailable: {0}', 'API de Codeberg no disponible: {0}')
    'err_nopage' = @('Não foi possível localizar o ZIP portátil na página oficial do OpenRGB.', 'Could not find the portable ZIP on the official OpenRGB page.', 'No se pudo encontrar el ZIP portátil en la página oficial de OpenRGB.')
    'ver_site' = @('versão estável publicada no site oficial', 'stable version published on the official website', 'versión estable publicada en el sitio oficial')
    'ask_close' = @('O OpenRGB está aberto. Para atualizar/substituir os arquivos portáteis, preciso fechá-lo. Deseja encerrá-lo agora?', 'OpenRGB is running. To update/replace the portable files it must be closed. Close it now?', 'OpenRGB está abierto. Para actualizar/reemplazar los archivos portátiles hay que cerrarlo. ¿Desea cerrarlo ahora?')
    'err_dlcancel' = @('Download cancelado. Feche o OpenRGB e execute o instalador novamente.', 'Download cancelled. Close OpenRGB and run the installer again.', 'Descarga cancelada. Cierre OpenRGB y ejecute el instalador de nuevo.')
    'err_url' = @('A URL retornada não pertence ao endereço oficial esperado do OpenRGB.', 'The returned URL does not belong to the expected official OpenRGB address.', 'La URL devuelta no pertenece a la dirección oficial esperada de OpenRGB.')
    'msg_downloading' = @('Baixando OpenRGB {0}: {1}', 'Downloading OpenRGB {0}: {1}', 'Descargando OpenRGB {0}: {1}')
    'log_dlstart' = @('Download iniciado: {0}', 'Download started: {0}', 'Descarga iniciada: {0}')
    'err_dlbad' = @('O download parece incompleto ou inválido.', 'The download looks incomplete or invalid.', 'La descarga parece incompleta o no válida.')
    'err_sha' = @('A verificação SHA-256 do pacote falhou.', 'SHA-256 verification of the package failed.', 'Falló la verificación SHA-256 del paquete.')
    'log_shaok' = @('SHA-256 do pacote conferido.', 'Package SHA-256 verified.', 'SHA-256 del paquete verificado.')
    'log_nosha' = @('A release não forneceu SHA-256 via API; origem HTTPS oficial e integridade ZIP serão verificadas.', 'The release did not provide a SHA-256 via the API; the official HTTPS source and ZIP integrity will be checked.', 'La versión no proporcionó SHA-256 por la API; se verificarán el origen HTTPS oficial y la integridad del ZIP.')
    'err_noexe' = @('O ZIP foi extraído, mas não contém OpenRGB.exe.', 'The ZIP was extracted but does not contain OpenRGB.exe.', 'El ZIP se extrajo, pero no contiene OpenRGB.exe.')
    'err_nofinal' = @('Não consegui localizar OpenRGB.exe depois da instalação.', 'Could not find OpenRGB.exe after installation.', 'No se encontró OpenRGB.exe después de la instalación.')
    'log_orgbinst' = @('OpenRGB instalado em: {0}', 'OpenRGB installed at: {0}', 'OpenRGB instalado en: {0}')
    'ask_keep' = @("OpenRGB já foi encontrado:`r`n{0}`r`n`r`nDeseja manter essa instalação?`r`n`r`nSim = manter | Não = baixar a versão portátil oficial", "OpenRGB was found:`r`n{0}`r`n`r`nDo you want to keep this installation?`r`n`r`nYes = keep | No = download the official portable version", "Se encontró OpenRGB:`r`n{0}`r`n`r`n¿Desea conservar esta instalación?`r`n`r`nSí = conservar | No = descargar la versión portátil oficial")
    'cancelled' = @('Instalação cancelada.', 'Installation cancelled.', 'Instalación cancelada.')
    'dlg_select' = @('Selecione o OpenRGB.exe', 'Select OpenRGB.exe', 'Seleccione OpenRGB.exe')
    'err_noselect' = @('Nenhum OpenRGB.exe foi selecionado.', 'No OpenRGB.exe was selected.', 'No se seleccionó ningún OpenRGB.exe.')
    'err_nopath' = @('Não foi possível configurar o caminho do OpenRGB.exe.', 'Could not configure the OpenRGB.exe path.', 'No se pudo configurar la ruta de OpenRGB.exe.')
    'msg_compiling' = @('Compilando o programa...', 'Compiling the program...', 'Compilando el programa...')
    'log_compiling' = @('Compilando OpenRGB-Accent-Sync.exe...', 'Compiling OpenRGB-Accent-Sync.exe...', 'Compilando OpenRGB-Accent-Sync.exe...')
    'log_exeok' = @('Executável gerado: {0}', 'Executable generated: {0}', 'Ejecutable generado: {0}')
    'log_done' = @('Instalação concluída. OpenRGB: {0}', 'Installation complete. OpenRGB: {0}', 'Instalación completada. OpenRGB: {0}')
    'msg_ok' = @('OpenRGB Accent Sync {0} instalado com sucesso!', 'OpenRGB Accent Sync {0} installed successfully!', '¡OpenRGB Accent Sync {0} instalado correctamente!')
    'msg_exe' = @('Executável: {0}', 'Executable: {0}', 'Ejecutable: {0}')
    'msg_shortcuts' = @('Atalhos criados na Área de Trabalho e no Menu Iniciar.', 'Shortcuts created on the Desktop and in the Start Menu.', 'Accesos directos creados en el Escritorio y en el menú Inicio.')
    'err_install' = @("A instalação não foi concluída:`r`n`r`n{0}`r`n`r`nConsulte install.log em {1}", "The installation was not completed:`r`n`r`n{0}`r`n`r`nSee install.log in {1}", "La instalación no se completó:`r`n`r`n{0}`r`n`r`nConsulte install.log en {1}")
    'err_prefix' = @('ERRO: {0}', 'ERROR: {0}', 'ERROR: {0}')
    'err_nocsc' = @('Compilador C# (.NET Framework 4) não encontrado em C:\Windows\Microsoft.NET.', 'C# compiler (.NET Framework 4) not found in C:\Windows\Microsoft.NET.', 'Compilador de C# (.NET Framework 4) no encontrado en C:\Windows\Microsoft.NET.')
    'err_nofile' = @('Arquivo não encontrado: {0}', 'File not found: {0}', 'Archivo no encontrado: {0}')
    'err_compile' = @("Falha ao compilar o programa:`r`n{0}", "Failed to compile the program:`r`n{0}", "Error al compilar el programa:`r`n{0}")
    'gen_fail' = @('A compilação falhou. Copie a mensagem acima e envie para análise.', 'Compilation failed. Copy the message above and send it for analysis.', 'La compilación falló. Copie el mensaje anterior y envíelo para su análisis.')
    'gen_ok' = @('Pronto! O arquivo OpenRGB-Accent-Sync.exe foi criado nesta pasta.', 'Done! OpenRGB-Accent-Sync.exe was created in this folder.', '¡Listo! Se creó OpenRGB-Accent-Sync.exe en esta carpeta.')
    'press_key' = @('Pressione qualquer tecla para continuar...', 'Press any key to continue...', 'Presione cualquier tecla para continuar...')
    'un_done' = @('OpenRGB Accent Sync removido. O OpenRGB não foi desinstalado.', 'OpenRGB Accent Sync removed. OpenRGB itself was not uninstalled.', 'OpenRGB Accent Sync eliminado. OpenRGB no se desinstaló.')
}

function T([string]$Key, [object[]]$FormatArgs) {
    $idx = @{ pt = 0; en = 1; es = 2 }[$script:LangCode]
    $text = $Key
    if ($script:Strings.ContainsKey($Key)) { $text = $script:Strings[$Key][$idx] }
    if ($FormatArgs -and $FormatArgs.Count -gt 0) { return ($text -f $FormatArgs) }
    return $text
}

function Wait-Key {
    Write-Host ''
    Write-Host (T 'press_key')
    try { [void][Console]::ReadKey($true) } catch { Start-Sleep -Seconds 4 }
}
