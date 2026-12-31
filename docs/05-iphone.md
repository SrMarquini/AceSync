# AceSync Estúdio 0.5.0 · iPhone 16 por USB

> A partir da [versão 0.5.1](05e-video.md), a observação tenta a prévia direta por GPU. As instruções de PNG abaixo continuam válidas para o modo de compatibilidade.

## Primeira sessão

1. No Windows x64, use o Mirract já configurado para o seu usuário. A referência testada foi a prévia 1.8.6-pre3 instalada em %LOCALAPPDATA%\Programs\Mirract. O programa e os drivers são externos ao pacote.
2. Conecte o iPhone 16, desbloqueie e use **Start mirroring** no Mirract. Habilite a API local no próprio Mirract. Para controlar, prepare Wired control ou Wireless control. Não é necessário alterar o MCP.
3. Extraia o ZIP completo e abra AceSync.exe. O aplicativo não tem assinatura digital. O pacote inclui o runtime do .NET 10. Não desative proteções do Windows.
4. Quando encontra a instalação e o arquivo de chave, o Estúdio abre em observação. Caso contrário, escolha **iPhone por USB** no topo. Se houver dois iPhones 16 conectados, mantenha somente a fonte pretendida. Não são selecionados automaticamente outros modelos, Android ou AirPlay.
5. **Encerrar** para a prévia deste aplicativo. O Mirract continua independente. **Reconectar** pede nova leitura. **Simulação** volta aos aparelhos fictícios da fase 04.

## O que cada controle faz

- **Observar** recebe quadros sem reservar a entrada. **Manual** solicita uma reserva exclusiva de 15 segundos, renovada durante o uso. Clique na imagem para focar o teclado. Arraste para deslizar, segure para toque longo e use a roda para rolar. O gesto é enviado quando o botão é solto.
- Letras A–Z, números, espaço, Enter, setas, Backspace, Delete e Escape usam eventos de tecla. Para acentos, pontuação e texto completo, use **Inserir texto** com um campo vazio em foco no iPhone. A colagem substitui o clipboard do celular. Responda a eventuais permissões no aparelho. Confira o resultado antes de repetir.
- **F9** ou **Observar** liberam o controle do AceSync. Ao trocar de janela, o controle manual é liberado. **F11** amplia a prévia, **Esc** restaura. **Ctrl+D** abre as opções. Desconexão ou mudança de geometria encerra a reserva. A observação pode retornar sozinha, sem reautorizar comandos.
- A rotação segue o quadro do iPhone. O botão de orientação mostra essa instrução. O áudio vem do Mirract. O alto-falante alterna o mudo da sessão do Mirract na saída padrão do Windows. Isso pode afetar outras transmissões desse processo. Sem sessão compatível, o botão abre o Mirract.
- A câmera salva o último quadro em PNG após escolher o arquivo. O círculo vermelho grava a prévia **sem áudio** usando o FFmpeg externo da instalação do Mirract. Escolha um arquivo MP4 novo. A gravação pode continuar minimizada. Pare antes de girar ou trocar de aplicativo no telefone para evitar capturar conteúdo privado. Mudança de geometria ou perda da imagem encerra a gravação. Para gravação nativa com áudio e vídeo de alta fluidez use a saída do Mirract.
- FPS mede a prévia PNG recebida pelo AceSync, com alvo máximo de aproximadamente 12 quadros/s. PNG · ms mede aquisição e decodificação, sem medir atraso total da interação. O aplicativo não inventa bateria ou FPS quando faltam dados.

## Agentes de IA

O servidor mirract existente continua sendo o único servidor MCP desta integração. O AceSync verifica o estado de reserva no Mirract. Quando aparece **Controle externo**, Manual fica indisponível. A API não identifica qual pessoa ou agente possui a sessão. Para interromper um cliente externo, use **Reclaim device control** no Mirract. O AceSync não revoga sessões alheias.

Em **Agentes de IA**, a instalação opcional de $acesync cria uma pasta nova em CODEX_HOME/skills/acesync ou no perfil padrão do Codex. Mostra o destino antes de instalar e recusa substituir uma pasta existente. Não configura servidores ou permissões. Depois de instalar, abra uma nova sessão do Codex. Para desfazer, remova somente a pasta dessa skill após verificar se não há alterações próprias.

## Limites e privacidade

A prévia pode exibir todo o conteúdo do telefone. Não há filtro de conteúdo ou garantia de isolamento por aplicativo. Utilize um aparelho de testes ou uma tela neutra. Uma skill não concede autorização e não substitui controles de acesso. A integração lê as configurações locais e usa a chave protegida do Mirract no contexto do usuário. Verifica o processo proprietário da conexão local antes do envio HTTP, sem proxy ou redirecionamento. A validação do caminho do executável não verifica sua assinatura. O AceSync não pede a leitura da área de transferência. Não há transmissão para a nuvem pelo adaptador.

## Validação e reprodução

Na raiz do projeto, em Windows com SDK .NET 10:

```powershell
dotnet run --project tests/AceSync.Tests -c Release
dotnet run --project tests/AceSync.Tests -c Release -- --check-mirract
dotnet run --project tests/AceSync.Tests -c Release -- --check-clip teste-novo.mp4
```

A primeira execução é offline após restaurar dependências. A segunda lê o estado real, sem comandos. A terceira usa a imagem fictícia do projeto como teste de gravação e exige o FFmpeg do Mirract. Para publicar, use o comando da fase 04. A pasta Licenses acompanha o executável.

## Evidências de 31/12/2026

Versão de desenvolvimento com o iPhone 16 físico, transmissão USB, entrada WirelessDirect e imagem de 1179 × 2556. O adaptador C# tocou na nota e digitou acesync. A janela WPF enviou Enter e clicou na tecla A do teclado virtual. F9 voltou a Observar. Uma reserva feita pelo MCP desabilitou Manual e, após liberação, a janela voltou a observar. Painel entre aproximadamente 10 e 11 FPS nas observações pontuais. O mixer detectou a sessão de áudio, sem alterar o volume para o teste. O MP4 sintético de 20 quadros foi decodificado integralmente.

Pendências de homologação física nesta versão incluem orientação, retorno após retirada do cabo, rota WiredDirect, rolagem e toque longo, texto com acentos pelo diálogo, silenciamento e reprodução audível, gravação do telefone e estabilidade prolongada. Não há comparação automática de Unicode nesta entrega.
