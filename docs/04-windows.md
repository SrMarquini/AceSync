# AceSync Estúdio 0.4.1 · Windows x64

Esta versão portátil usa WPF e .NET 10. Simula a sessão no próprio processo, sem API, rede, driver, conta ou celular. Nenhum botão envia comandos ao aparelho, altera o Mirract ou salva capturas. O histórico de até 100 eventos existe apenas durante a execução. A autorização do Codex é ilustrativa e não inicia um agente.

## Usar

Extraia o ZIP inteiro, mantenha Licenses junto ao executável e abra AceSync.exe. O pacote autocontido não exige instalação do .NET nem privilégios administrativos. Na primeira inicialização, o runtime pode extrair bibliotecas em uma pasta temporária. O executável não possui assinatura de editor. Não desative proteções do sistema.

- **Ctrl+D** abre a seleção entre iPhone 16 e Pixel 9 simulados.
- **F11** amplia e restaura a prévia. **Esc** sai da prévia ampliada.
- **Agentes de IA** abre a simulação. O botão Retomar controle aparece durante a sessão.
- **F9** retoma o controle simulado quando a janela principal está ativa. A autorização expira em 60 segundos e o modo volta para observação.
- **Ajustes** oferece perda de conexão, motor indisponível e ausência de dispositivo. Use Reconectar ou Escolher para recuperar. Em janela compacta, Dispositivos, Agentes de IA e Atividade também ficam em Ajustes.
- A rotação revoga o controle. A troca de aparelho encerra a gravação simulada e reinicia a sessão. Os dados de desempenho e bateria são exemplos fixos.

## Desenvolvimento

Use o SDK .NET 10 no Windows, na raiz do repositório.

```powershell
dotnet run --project src/AceSync.Windows -c Release
dotnet run --project tests/AceSync.Tests -c Release
python -B -m unittest discover -s tests -v
```

Para exportar as prévias do teste, passe depois de `--` o caminho absoluto de uma pasta existente. O ensaio cria uma janela sem foco e testa componentes WPF com dados fictícios. A tolerância de um pixel lógico cobre arredondamentos no escalonamento de DPI.

Para gerar o pacote:

```powershell
dotnet publish src/AceSync.Windows -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o artifacts/windows
Compress-Archive -Path artifacts/windows/* -DestinationPath artifacts/AceSync-win-x64.zip
```

## Estrutura

- src/AceSync.Core mantém o estado da demonstração e aceita relógio monotônico injetável.
- src/AceSync.Windows contém a janela WPF, tema, diálogos e recursos. As imagens e ícones derivam dos vetores de design/. As fontes estáticas 400 e 600 derivam de Space Grotesk. As licenças SIL OFL e MIT acompanham a distribuição.
- tests/AceSync.Tests exercita as transições, expiração, janela nativa, diálogos, retomada, orientação e modo compacto.

A fase 05 deverá introduzir o adaptador iOS em observação, com separação clara da simulação. A implementação atual não é um mecanismo de isolamento para sessões físicas.
