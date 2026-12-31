# AceSync Estúdio 0.5.1 · Prévia direta

## Início rápido

Extraia todo o pacote Windows x64. O executável portátil ainda não é assinado. Use a instalação existente do Mirract com API local e um único iPhone 16 transmitindo por USB. Abra o painel principal de espelhamento do Mirract e deixe a janela aberta, mesmo atrás do AceSync. Inicie AceSync.exe e escolha Observar. O Windows pode destacar a janela capturada. Não é necessário desabilitar as proteções do sistema.

Em **Desempenho** confira a origem da imagem. O indicador GPU · JANELA mostra o recorte da janela do Mirract. Passe o ponteiro pelo indicador para conferir as dimensões. O campo Resolução mostra a fonte USB. Aumente a prévia do Mirract para melhorar a nitidez. Não confunda a resolução da tela do telefone com a quantidade de pixels capturados na janela.

Em **Ajustes → Usar apenas PNG** é possível escolher a rota original durante a sessão. **Ativar prévia direta** permite tentar a GPU de novo. O simulador continua independente. Consulte também o [guia da fase 05](05-iphone.md).

| Situação | Vídeo e comportamento |
|---|---|
| Uma fonte em observação, janela verificada | Windows Graphics Capture → recorte Direct3D 11 → cópia de memória → WriteableBitmap WPF |
| Mirract minimizado, prévia sem geometria válida ou captura incompatível | Volta para PNG e tenta recuperar a janela periodicamente |
| Controle manual | PNG original para preservar coordenadas e não confundir moldura com área de toque |
| Captura em arquivo | Solicita PNG nativo atualizado. Não salva a janela inteira |
| Gravação | Caminho PNG e FFmpeg anterior, MP4 sem áudio. Não é gravação em 60 FPS |
| Troca de geometria, perda de fonte e encerramento | Descarta quadros pendentes e encerra controle local. Não assume reservas externas |

## Som

O Mirract continua responsável pela saída de áudio. O AceSync não cria uma segunda reprodução. O alto-falante do painel atua na sessão do Mirract do mixer padrão, quando disponível.

1. Reproduza no telefone um teste de flashes e bipes alinhados. No arquivo de referência, a barra dourada acende a cada dois segundos. Observe na janela do AceSync.
2. Mantenha zero para menor latência. Se o som chegar **depois** do flash, escolha Ajustes → Sincronismo de áudio e experimente 16, 33 ou 50 ms de atraso no vídeo. Também há 83, 100 e 150 ms. A escolha vale só na prévia direta, até encerrar o programa.
3. Se o som chegar **antes**, deixe em zero. Esse ajuste não adianta vídeo nem altera o relógio do Mirract. Confira a saída escolhida e a sincronização no próprio Mirract. Não use a opção de offset de gravação para corrigir a reprodução.
4. Para homologação, filme tela e saída de som juntas com um segundo dispositivo. Compare os instantes das transições e dos bipes em vários pontos. Anote saída física, fones Bluetooth e mudança do erro ao longo do tempo. Desvio constante e deriva exigem tratamentos diferentes.

O ajuste é manual. A fila por tempo tem no máximo 20 quadros e 48 MiB de dados de imagem. Descarta excesso e quadros vencidos, em vez de manter atraso crescente. Com zero não há fila de compensação. O valor solicitado é aproximado e depende do ritmo da fonte e do agendamento do Windows.

## Privacidade e compatibilidade

O modo direto captura a superfície da janela do Mirract em memória de GPU. Verifica processo, janela, propriedade de prévia, posição, dimensões e geometria. Copia para a CPU só o retângulo da prévia. Não captura o desktop, não injeta código no Mirract e não acessa o microfone. A moldura ou conteúdo sobreposto nessa região pode aparecer. Não é isolamento por aplicativo. Para telas sensíveis, encerre a prévia e o espelhamento.

A identificação da área usa propriedades de janela da implementação Mirract 1.8.6-pre3. Elas podem mudar em versões futuras. Mantenha o modo PNG disponível. Requer Windows 10 build 19041 ou posterior, .NET 10 para compilação e driver D3D11 compatível. O pacote autocontido inclui o runtime. Não empacota o Mirract.

## Medições locais · 31/12/2026

Notebook Windows build 26300, painel a 120 Hz, GPU RTX 3050 Laptop. iPhone 16, vídeo USB, comandos WirelessDirect. Janela 1920 × 1020 e recorte 374 × 753. O teste usa o mesmo capturador do aplicativo e uma janela de medição separada do contador da interface. Não salva tela ou áudio.

| Amostra | FPS entregues | Mudanças/s em 16 linhas | Cópia p50 / p95 |
|---|---:|---:|---:|
| 5,15 s | 47,4 | 21,6 | 1,1 / 1,7 ms |
| 6,09 s | 57,8 | 51,1 | 1,3 / 1,9 ms |
| 15,04 s, 900 quadros | 59,8 | 48,5 | 1,4 / 1,7 ms |
| 3,20 s com atraso solicitado de 50 ms | 45,3 | 44,4 | 1,1 / 1,7 ms |

O indicador do aplicativo chegou a 59,7 FPS e caiu para a rota PNG ao minimizar o Mirract. A rota direta voltou após restaurar a janela. O cenário variou entre amostras. Alterações nas linhas são apenas um indicador de conteúdo novo. Não comprovam cadência do iPhone ou apresentação física de cada quadro.

A métrica de cópia mede o trabalho local após receber o evento do Windows até escrever o bitmap, sem o atraso intencional. Não inclui codificação e transporte do aparelho, espera anterior ao evento, varredura do monitor ou tempo de áudio. Em modo PNG a medição antiga é de aquisição e decodificação. As duas métricas têm fronteiras diferentes.

## Reprodução

Na raiz, com o SDK .NET 10, use:

```powershell
dotnet run --project tests/AceSync.Tests -c Release
dotnet run --project tests/AceSync.Tests -c Release -- --preview-probe 15
dotnet run --project tests/AceSync.Tests -c Release -- --preview-probe 15 50
```

O primeiro comando executa testes offline após restaurar dependências. Os demais exigem tela de teste autorizada e transmissão ativa. Primeiro argumento em segundos de 3 a 60, segundo em milissegundos de 0 a 150. Há um segundo inicial de aquecimento.

**Parecer parcial.** Próximo de 60 FPS entregues em uma amostra. Sem garantia sustentada de 60 FPS distintos, latência ponta a ponta ou sincronismo físico. Ainda requer ensaio longo de movimentação, troca de escala, rotação, controle manual durante reconexão e medição externa de áudio.
