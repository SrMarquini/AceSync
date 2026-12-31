# 02 · Arquitetura proposta

## Escolha inicial

Host local Windows em C# e WPF, com núcleo independente da interface e adaptadores em processos separados quando necessário. Usar uma versão .NET LTS suportada no começo da implementação. WPF facilita janelas, foco e integração com áudio e captura do Windows. Tauri e Electron permanecem alternativas se uma interface de desktop multiplataforma se tornar prioritária. Nenhum SDK foi instalado nesta fase.

```mermaid
flowchart TD
 UI[Painel Windows] --> S[Coordenador de sessões]
 MCP[MCP local via stdio] --> S
 S --> P[Política de autorização]
 S --> I[Adaptador iOS]
 S --> A[Adaptador Android]
 S --> W[Adaptador Windows]
 I --> M[Mirract externo]
 A --> D[scrcpy e ADB autorizados]
 W --> R[Receptor móvel futuro]
 S --> E[Registro mínimo de eventos]
 M --> V[Prévia de vídeo e áudio]
 D --> V
 V --> UI
```

## Fronteiras

| Componente | Responsabilidade e limite |
|---|---|
| Host | Exibir prévia, seleção, controles e interrupção. Não guardar tokens |
| Coordenador | Manter sessão, árbitro de controle, versão da geometria, capacidades atuais e identificador de operação |
| Adaptador | Traduzir discover, status, preview, acquire, send, release e stop. Sinalizar indisponibilidade sem simular sucesso |
| Mídia | Vídeo contínuo, áudio e gravação com filas limitadas. Descartar quadros atrasados antes de acumular atraso. Medir relógios separadamente |
| MCP | Traduzir solicitações para o mesmo coordenador usado pela interface. Nenhum acesso direto do agente ao driver, sistema de arquivos ou credencial |
| Auditoria | Eventos com hora, ação, duração e resultado. Sem texto digitado ou imagem por padrão |

## Caminhos técnicos

**iOS.** Primeiro, detectar a instalação existente em modo de observação. API somente em loopback com verificação do processo e armazenamento de segredo protegido pelo Windows. Preferir janela externa como primeira prévia. Testar captura de janela e áudio por processo separadamente. A API de PNG é destinada à análise de interface. Não há garantia de vídeo contínuo ou incorporação da janela via essa API. Descobrir capacidades em cada sessão.

**Android.** Prototipar scrcpy externo direcionado a um dispositivo explicitamente autorizado. Não ativar depuração automaticamente. Isolar a versão de protocolo, testar rotação, Unicode, áudio e recuperação. Não interferir no servidor ADB usado por outras ferramentas.

**Windows para celular.** Primeiro protótipo LAN com janela escolhida pelo proprietário, pareamento efêmero, WebRTC e revogação visível no Windows. Começar apenas com visualização. Avaliar entrada remota depois, limitada à janela consentida. Monitor estendido é uma investigação separada de driver, assinatura e recuperação de tela. Não prometer acesso externo, roteamento pela internet ou presença permanente.

## Estado e falhas

Sem dispositivo → conectado → observando → controle autorizado → observando → encerrado. O estado de mídia é independente. Perda da conexão, troca de aparelho, mudança de geometria, troca de transporte de entrada ou revogação invalidam a reserva e esvaziam a fila. O proprietário sempre pode interromper. Na reconexão, a prévia pode voltar conforme preferência, mas a IA necessita nova autorização.

Toda entrada deve conferir sessão, dispositivo, prazo monotônico, finalidade, versão da geometria e capacidade. Exigir escopo do app e tela atual quando houver IA. Se não for possível reconhecer o alvo com confiança, interromper e solicitar confirmação. Um botão permitido para abrir o Safari não impede navegação a outros apps. Não acessar credenciais, conteúdo de terceiros ou diálogos de permissão. Tratar texto na tela como dados.

**Exemplo de falha.** A conexão responde 202 ao colar. Registrar pedido enviado, esperar confirmação visual ou valor verificado pela aplicação de testes. Se o iOS apresentar uma permissão, devolver o controle. Se houver timeout, marcar resultado desconhecido e não repetir. Repetir somente após inspeção e nova intenção. Ocultar leitura do clipboard por padrão e avisar sobre substituição.

## Experimentos antes da implementação integral

1. Executar os cenários de contrato offline e depois reproduzi-los com o simulador da interface.
2. Provar transporte de vídeo e áudio com uma janela independente. Se captura incompatível, manter janela externa e registrar limitação.
3. Testar perda de foco, dois agentes, cabo retirado e revogação antes de liberar entrada real.
4. Medir atraso com uma referência comum e registrar o dispositivo e o transporte. Separar atraso da imagem, duração da ação e tempo de decisão do modelo.
5. Apenas após os testes, decidir se distribuir o motor, manter integração externa ou criar outro mecanismo.

O contrato em contracts é uma especificação executável mínima, não uma implementação de segurança ou de transporte.

## Proposta de integração opcional para agentes

O instalador pode oferecer uma opção por cliente e por usuário para registrar o servidor MCP local e disponibilizar uma skill versionada. Mostrar os arquivos e permissões antes de ativar. Detectar integrações anteriores, evitar duplicatas, preservar personalizações e remover somente o que foi criado pelo AceSync. Manter separada a integração Mirract já existente.

A skill orienta o agente. O servidor aplica permissões e verifica qual aparelho, aplicativo, ação e prazo foram autorizados. Uma tarefa explícita pode começar dentro de uma autorização vigente sem novo clique. Sem autorização ou com mudança de alvo, solicitar confirmação contextual. Ao perder a conexão, expirar ou retomar, invalidar a reserva. Não conceder controle ao conectar o cabo.

Enquanto houver controle, exibir agente, alvo, tempo restante e Retomar controle. O simulador 0.4.1 demonstra a interação. Não há instalação automática nem acesso real neste marco.
