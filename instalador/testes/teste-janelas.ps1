# =====================================================================
# SRGMEE - teste automático das janelas (Windows PowerShell 5.1)
#
# Abre a aplicação e usa-a como uma pessoa faria, através da UI Automation
# do Windows: escreve nos campos, carrega nos botões e confirma que aparecem
# os textos esperados. Guarda uma captura de ecrã de cada passo.
#
#   -Modo SemConfiguracao : sem appsettings.local.json; confirma que o ecrã
#                           de entrada explica o que falta.
#   -Modo Completo        : com MySQL e dados de exemplo; percorre a área do
#                           professor (leitor + carrinho + pedido) e a do
#                           administrador (aprovar, equipamentos, utilizadores,
#                           movimentos).
#
# Uso: .\teste-janelas.ps1 -Exe "C:\Program Files\SRGMEE\SRGMEE.Desktop.exe" -Modo Completo -Capturas .\capturas
# =====================================================================
param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [ValidateSet("SemConfiguracao", "Completo")][string]$Modo = "Completo",
    [string]$Capturas = ".\capturas"
)
$ErrorActionPreference = "Stop"
trap {
    Write-Host "::error::Erro inesperado no teste: $($_.Exception.Message) (linha $($_.InvocationInfo.ScriptLineNumber))"
    try { Captura "erro-inesperado" } catch { }
    if ($script:processo -and -not $script:processo.HasExited) { $script:processo.Kill() }
    exit 1
}
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing

$AE = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]
$CT = [System.Windows.Automation.ControlType]
New-Item -ItemType Directory -Force -Path $Capturas | Out-Null
$script:passo = 0
$script:janela = $null
$script:processo = $null

function Ok($texto) { Write-Host "::notice::OK - $texto" }
function Falhar($texto) {
    Captura "erro"
    Write-Host "::error::$texto"
    if ($script:processo -and -not $script:processo.HasExited) { $script:processo.Kill() }
    exit 1
}

function Captura($nome) {
    try {
        $r = $script:janela.Current.BoundingRectangle
        if ($r.Width -le 0) { $r = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds }
        $bmp = New-Object System.Drawing.Bitmap ([int]$r.Width), ([int]$r.Height)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.CopyFromScreen([int]$r.X, [int]$r.Y, 0, 0, $bmp.Size)
        $script:passo++
        $ficheiro = Join-Path $Capturas ("{0:00}-{1}.png" -f $script:passo, $nome)
        $bmp.Save($ficheiro, [System.Drawing.Imaging.ImageFormat]::Png)
        $g.Dispose(); $bmp.Dispose()
    } catch { Write-Host "Captura falhou: $_" }
}

# Procura um elemento cujo nome contém o texto (botões, textos, janelas).
function Encontrar($texto, $raiz = $null, [int]$segundos = 15, $tipo = $null) {
    if (-not $raiz) { $raiz = $script:janela }
    $limite = (Get-Date).AddSeconds($segundos)
    while ((Get-Date) -lt $limite) {
        $todos = $raiz.FindAll($TS::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
        foreach ($e in $todos) {
            try {
                if ($e.Current.Name -and $e.Current.Name.Contains($texto)) {
                    if (-not $tipo -or $e.Current.ControlType -eq $tipo) { return $e }
                }
            } catch { }
        }
        Start-Sleep -Milliseconds 400
    }
    return $null
}

function Esperar($texto, $descricao, [int]$segundos = 15) {
    $e = Encontrar $texto -segundos $segundos
    if (-not $e) { Falhar "Não apareceu: $descricao («$texto»)" }
    Ok $descricao
    return $e
}

# Prefere o botão cujo nome termina no texto (ex.: «☷   Requisições» no menu)
# a outros que só o contêm (ex.: «Requisições pendentes»).
function Clicar($texto, $descricao) {
    $b = $null
    $limite = (Get-Date).AddSeconds(15)
    while (-not $b -and (Get-Date) -lt $limite) {
        $botoes = $script:janela.FindAll($TS::Descendants, (New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $CT::Button)))
        $candidatos = @($botoes | Where-Object { $_.Current.Name -and $_.Current.Name.Contains($texto) -and $_.Current.IsEnabled })
        $b = $candidatos | Where-Object { $_.Current.Name.Trim().EndsWith($texto) } | Select-Object -First 1
        if (-not $b) { $b = $candidatos | Select-Object -First 1 }
        if (-not $b) { Start-Sleep -Milliseconds 400 }
    }
    if (-not $b) { Falhar "Botão não encontrado: «$texto»" }
    $b.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 700
    if ($descricao) { Ok $descricao }
}

# Campos de texto pela ordem em que aparecem (o placeholder é o texto inicial).
function CampoComTexto($texto) {
    $edits = $script:janela.FindAll($TS::Descendants, (New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $CT::Edit)))
    foreach ($e in $edits) {
        try {
            $v = $e.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
            if ($v -eq $texto) { return $e }
        } catch { }
    }
    return $null
}

function Escrever($campo, $valor) {
    $campo.SetFocus()
    Start-Sleep -Milliseconds 200
    $campo.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($valor)
    Start-Sleep -Milliseconds 200
}

# Fecha uma caixa de mensagem (MessageBox) pelo título e devolve o texto dela.
function FecharMensagem($titulo) {
    $limite = (Get-Date).AddSeconds(15)
    while ((Get-Date) -lt $limite) {
        $caixa = $script:janela.FindFirst($TS::Descendants, (New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $titulo)))
        if (-not $caixa) { $caixa = $AE::RootElement.FindFirst($TS::Children, (New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $titulo))) }
        if ($caixa -and $caixa.Current.ControlType -eq $CT::Window) {
            # Nesta caixa os textos e o botão OK aparecem como painéis: ler todos os nomes.
            $elementos = @($caixa.FindAll($TS::Descendants, [System.Windows.Automation.Condition]::TrueCondition))
            $mensagem = ($elementos | ForEach-Object { $_.Current.Name } | Where-Object { $_ -and $_ -notmatch '^(OK|&OK|Ok)$' }) -join " "
            Write-Host "Mensagem «$titulo»: $mensagem"
            Captura ("mensagem-" + ($titulo -replace '[^A-Za-z]', ''))
            # Fecha com o OK se for clicável; senão Enter (a caixa está ativa e OK é o predefinido).
            $ok = $elementos | Where-Object { $_.Current.Name -match '^(OK|&OK|Ok)$' } | Select-Object -First 1
            $fechou = $false
            if ($ok) {
                try { $ok.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); $fechou = $true } catch { }
            }
            if (-not $fechou) { [System.Windows.Forms.SendKeys]::SendWait("{ENTER}") }
            Start-Sleep -Milliseconds 700
            return $mensagem
        }
        Start-Sleep -Milliseconds 400
    }
    Falhar "Não apareceu a mensagem «$titulo»"
}

# Espera por uma janela de diálogo (caixa de confirmação ou janela de texto) pelo título.
function EsperarJanela($titulo) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, $titulo)
    $limite = (Get-Date).AddSeconds(15)
    while ((Get-Date) -lt $limite) {
        $j = $script:janela.FindFirst($TS::Descendants, $cond)
        if (-not $j) { $j = $AE::RootElement.FindFirst($TS::Children, $cond) }
        if ($j -and $j.Current.ControlType -eq $CT::Window) { Start-Sleep -Milliseconds 500; return $j }
        Start-Sleep -Milliseconds 400
    }
    Falhar "Não apareceu a janela «$titulo»"
}

# Não deve existir nenhum botão com este nome (ex.: ação que já não se aplica).
function NaoExisteBotao($texto, $descricao) {
    Start-Sleep -Seconds 1
    $botoes = $script:janela.FindAll($TS::Descendants, (New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $CT::Button)))
    if ($botoes | Where-Object { $_.Current.Name -eq $texto }) { Falhar "Ainda aparece o botão «$texto»" }
    Ok $descricao
}

function Entrar($email, $palavraPasse) {
    $campoEmail = CampoComTexto "nome@escola.pt"
    if (-not $campoEmail) { Falhar "Campo de email não encontrado" }
    Escrever $campoEmail $email
    $pw = $script:janela.FindFirst($TS::Descendants, (New-Object System.Windows.Automation.PropertyCondition($AE::IsPasswordProperty, $true)))
    if (-not $pw) { Falhar "Campo de palavra-passe não encontrado" }
    $pw.SetFocus()
    $teclas = $palavraPasse -replace '([+^%~(){}\[\]])', '{$1}'
    [System.Windows.Forms.SendKeys]::SendWait($teclas)
    Clicar "Entrar"
}

# ------------------------------------------------------------ arrancar
$script:processo = Start-Process -FilePath $Exe -PassThru
$limite = (Get-Date).AddSeconds(60)
while ($script:processo.MainWindowHandle -eq 0 -and (Get-Date) -lt $limite) {
    Start-Sleep -Milliseconds 500
    $script:processo.Refresh()
    if ($script:processo.HasExited) { Falhar "A aplicação fechou-se ao arrancar (código $($script:processo.ExitCode))" }
}
if ($script:processo.MainWindowHandle -eq 0) { Falhar "A janela não apareceu em 60 segundos" }
$script:janela = $AE::FromHandle($script:processo.MainWindowHandle)
$script:janela.SetFocus()
Ok "Janela aberta: $($script:janela.Current.Name)"
Esperar "Iniciar sessão" "Ecrã de entrada" | Out-Null
Captura "entrada"

if ($Modo -eq "SemConfiguracao") {
    Esperar "Falta o ficheiro appsettings.local.json" "Sem configuração, o ecrã de entrada explica o que falta" | Out-Null
    Captura "sem-configuracao"
    $script:processo.Kill()
    exit 0
}

# ------------------------------------------------------------ professor
Entrar "professor@escola.pt" "Demo#2026"
Esperar "O que precisa para a próxima aula?" "Professor entrou e vê o painel" -segundos 20 | Out-Null
Esperar "Olá, Mariana" "Nome do professor no painel" | Out-Null
Captura "professor-painel"

Clicar "Material disponível" "Catálogo aberto"
Esperar "Portátil Lenovo ThinkPad E14" "Catálogo mostra equipamentos da base de dados" | Out-Null
Captura "professor-catalogo"

Clicar "Visão geral"
Clicar "Nova requisição" "Nova requisição aberta"
Esperar "Material a requisitar" "Cartão do carrinho" | Out-Null
Esperar "Leitor pronto" "Leitor de códigos de barras pronto" | Out-Null
Captura "professor-carrinho-vazio"

# Simula o leitor USB: escreve o código e Enter no campo com foco.
[System.Windows.Forms.SendKeys]::SendWait("2000000000251{ENTER}")
Esperar "Tablet Samsung Galaxy Tab A9 adicionado ao carrinho" "Leitura 1: tablet entrou no carrinho" | Out-Null
[System.Windows.Forms.SendKeys]::SendWait("2000000000251{ENTER}")
Esperar "agora 2 no carrinho" "Leitura 2: quantidade aumentou" | Out-Null
[System.Windows.Forms.SendKeys]::SendWait("9999999999999{ENTER}")
Esperar "Nenhum equipamento tem o código 9999999999999" "Código desconhecido dá aviso" | Out-Null
[System.Windows.Forms.SendKeys]::SendWait("2000000000459{ENTER}")
Esperar "Projetor Epson EB-W06 adicionado ao carrinho" "Leitura 3: projetor entrou no carrinho" | Out-Null
Esperar "Total: 3 unidades de 2 equipamentos" "Total do carrinho" | Out-Null
Captura "professor-carrinho"

$local = CampoComTexto "Sala 12 · Bloco B"
if (-not $local) { Falhar "Campo do local não encontrado" }
Escrever $local "Laboratório 2"
$finalidade = CampoComTexto "Indique a finalidade da requisição"
if (-not $finalidade) { Falhar "Campo da finalidade não encontrado" }
Escrever $finalidade "Teste automático das janelas"
Captura "professor-formulario"
Clicar "Enviar pedido para aprovação"
$msg = FecharMensagem "Pedido criado"
if ($msg -notmatch "REQ-\d{4}-\d{4}") { Falhar "A mensagem de confirmação não tem o número do pedido: $msg" }
$numero = [regex]::Match($msg, "REQ-\d{4}-\d{4}").Value
Ok "Pedido gravado: $numero"
Esperar $numero "O pedido aparece em As minhas requisições" | Out-Null
Esperar "2 × Tablet Samsung Galaxy Tab A9" "Itens do pedido" | Out-Null
Captura "professor-requisicoes"

Clicar "Histórico" "Histórico aberto"
Captura "professor-historico"
Clicar "Terminar sessão" "Sessão do professor terminada"

# ------------------------------------------------------------ administrador
Esperar "Iniciar sessão" "Voltou ao ecrã de entrada" | Out-Null
Entrar "admin@escola.pt" "Demo#2026"
Esperar "Gestão do material eletrónico" "Administrador entrou e vê o painel" -segundos 20 | Out-Null
Captura "admin-painel"

Clicar "Requisições" "Lista de requisições"
Clicar "Todas (" "Filtro «Todas»"
Esperar $numero "O pedido do professor aparece ao administrador" | Out-Null
Captura "admin-requisicoes"

# Ciclo completo do pedido: aprovar -> entregar -> registar devolução.
Clicar "Aprovar $numero" "Carregou em Aprovar no $numero"
Esperar "Entregar $numero" "Estado mudou para Aprovada (já se pode entregar)" | Out-Null
NaoExisteBotao "Aprovar $numero" "O botão Aprovar desapareceu do pedido"
Captura "admin-aprovado"

Clicar "Entregar $numero" "Carregou em Entregar"
$confirmar = EsperarJanela "Entregar $numero"
Captura "admin-confirmar-entrega"
[System.Windows.Forms.SendKeys]::SendWait("{ENTER}")   # «Sim» é o botão predefinido
Esperar "Registar devolução $numero" "Estado mudou para Em utilização (entregue)" | Out-Null
Captura "admin-entregue"

Clicar "Registar devolução $numero" "Carregou em Registar devolução"
$dialogo = EsperarJanela "Devolução de $numero"
[System.Windows.Forms.SendKeys]::SendWait("Material devolvido em bom estado")
Captura "admin-nota-devolucao"
$confirmarBotao = Encontrar "Confirmar" -raiz $dialogo -segundos 5 -tipo $CT::Button
if (-not $confirmarBotao) { Falhar "Botão Confirmar da devolução não encontrado" }
$confirmarBotao.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
Start-Sleep -Seconds 1
NaoExisteBotao "Registar devolução $numero" "Devolução registada (o botão desapareceu)"
Captura "admin-devolvido"

Clicar "Equipamentos" "Equipamentos abertos"
Esperar "Novo equipamento" "Botão de novo equipamento" | Out-Null
Captura "admin-equipamentos"
Clicar "Novo equipamento" "Formulário de equipamento"
Esperar "Dados do equipamento" "Formulário aberto" | Out-Null
Captura "admin-novo-equipamento"
Clicar "Voltar aos equipamentos"

Clicar "Utilizadores" "Utilizadores abertos"
Esperar "Nova conta" "Formulário de nova conta" | Out-Null
Esperar "Mariana Silva" "Lista de utilizadores" | Out-Null
Captura "admin-utilizadores"

Clicar "Movimentos de stock" "Movimentos abertos"
Esperar "Reserva" "Movimento de reserva da aprovação" | Out-Null
Esperar "Entrega" "Movimento de entrega" | Out-Null
Esperar "Devolução" "Movimento de devolução" | Out-Null
Captura "admin-movimentos"

Clicar "Terminar sessão" "Sessão do administrador terminada"

# ------------------------------------------------------------ professor vê o resultado
Esperar "Iniciar sessão" "Voltou ao ecrã de entrada" | Out-Null
Entrar "professor@escola.pt" "Demo#2026"
Esperar "O que precisa para a próxima aula?" "Professor entrou outra vez" -segundos 20 | Out-Null
Clicar "Histórico" "Histórico aberto"
Esperar $numero "O pedido $numero passou para o histórico" | Out-Null
Esperar "Devolvida" "Aparece como Devolvida" | Out-Null
Captura "professor-historico-final"
Clicar "Terminar sessão"
$script:processo.Kill()
Ok "Teste das janelas concluído sem erros"
exit 0
