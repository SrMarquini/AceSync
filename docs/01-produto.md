# 01 · Definição do produto

**Problema.** Hoje o usuário precisa saber qual programa inicia a imagem, qual canal controla o telefone e se um comando recebido produziu efeito. A central unifica essas três respostas e permite retomar a operação manual.

**Primeiros usuários.** Desenvolvedor que testa apps no próprio telefone, apresentador que compartilha uma janela e profissional de QA que compara o mesmo fluxo em dois aparelhos. O primeiro cenário será o desenvolvedor com Windows e iPhone 16.

## Jornada do primeiro protótipo

1. Abrir a central e selecionar um aparelho por apelido. Se não houver fonte, explicar como conectar. Se o motor estiver ausente, oferecer demonstração com dados simulados.
2. Ver o estado da imagem, áudio e controle separadamente. Iniciar em observação. Permitir compartilhar uma janela limpa, sem incluir painel de controle ou notificações da central.
3. Escolher operação manual ou autorizar um agente por tempo limitado. Exibir origem dos comandos, aplicativo alvo, prazo e ação de retomar.
4. No campo de teste, inserir uma amostra em português, confirmar o resultado e mostrar divergências. Diante de aviso do iOS, devolver o controle ao proprietário.
5. Encerrar, liberar a reserva e emitir resumo sem conteúdo pessoal. Gravação e evidências são opções explícitas.

## Prioridades e marcos de aceite propostos

| ID | Entrega | Critério verificável |
|---|---|---|
| M01 | Painel Windows e simulador | Nenhum aparelho, ocupado, observação, perda de conexão e retomada visualmente distinguíveis. Sem alteração das instalações externas |
| M02 | iOS local | Identificar o aparelho autorizado. Com imagem USB e troca de canal de controle, atualizar o painel e invalidar comandos antigos. Demonstrar vídeo e áudio audível |
| M03 | Operação manual | Clique, gesto, scroll e tecla em campo de teste. Impedir ação com geometria vencida. Retomar encerra autorização e bloqueia o próximo comando |
| M04 | IA supervisionada | Um controlador ativo por aparelho. Recusar concorrência, perda de foco, destino desconhecido e prazo expirado. Nenhuma repetição cega |
| M05 | Texto e evidência | Três ciclos por transporte, sem duplicação. Verificar diferença entre NFC e igualdade exata. Só exportar capturas revisadas |
| M06 | Qualidade da projeção | Medir resolução, FPS efetivos, p50/p95 de atraso ponta a ponta com referência visual e desvio de áudio por 10 minutos. Comparar com o Mirract nas mesmas condições |
| M07 | Android | Repetir M02–M05 em aparelho físico, documentando diferenças. Não tratar emulador como prova final |
| M08 | Windows para celular | Uma janela autorizada numa LAN privada, vídeo primeiro, retorno de comandos opcional, revogação local e encerramento sem reconexão implícita |
| M09 | Monitor estendido | Windows reconhece superfície adicional e move uma janela para ela sem duplicar a tela principal |
| M10 | Laboratório de QA | Roteiro comum para iOS e Android com relatório separado por aparelho, evidências filtradas e interrupção independente |

Primeira entrega de desenvolvimento proposta para M01. M02–M06 formam o primeiro produto utilizável. M07–M10 pertencem à expansão. Internet, controle não supervisionado, drivers próprios, contas, sincronização em nuvem e transmissão pública ficam fora do protótipo.

## Experiência e produto

Interface em português, navegação por teclado, estados com texto além de cor. Ações de gravar e controlar separadas. Não exibir dados desconhecidos como zero. A tela principal deve responder qual dispositivo, quem controla, por qual canal e como interromper. Preferir instrução acionável a erro técnico cru.

O projeto aberto AceSync usa licença MIT. Antes de distribuir executáveis, escolher suporte mínimo, hardware de referência e metas de desempenho a partir dos ensaios. Sem cobrança, atualização remota ou telemetria por padrão.
