# 02 · Dependências e distribuição

Inventário técnico preliminar de 31/12/2026. A fase 03 acrescentou o protótipo e as fontes Kanit e Space Grotesk, distribuídas com os avisos SIL OFL em design/fonts/. Nenhum destes motores foi incorporado.

| Item | Evidência | Decisão para o protótipo |
|---|---|---|
| [Mirract](https://github.com/RayrenSX/iPhoneMirror/tree/v1.8.6-pre3) | README e LICENSE indicam GPL-3.0-only para o código original. [Componentes de terceiros](https://github.com/RayrenSX/iPhoneMirror/blob/v1.8.6-pre3/THIRD_PARTY_NOTICES.md) | Manter a instalação anterior. Avaliar interoperabilidade por interface documentada |
| [SDK Python Mirract](https://github.com/RayrenSX/iPhoneMirror/blob/v1.8.6-pre3/sdk/python/pyproject.toml) | GPL-3.0-only. A integração atual usa a versão 1.8.5 | Não copiar SDK nem empacotar a extensão existente |
| [KeyCast](https://github.com/ThiagoRufo/keycast-android/blob/3dba64dc3f42dc2ee6d09ffd3065cfcf683d887d/LICENSE) | MIT no repositório | Referência. Se reutilizado, preservar o aviso e analisar cada binário separadamente |
| [scrcpy](https://github.com/Genymobile/scrcpy/blob/master/LICENSE) | Apache-2.0 no código principal | Fixar versão, inventariar dependências, licença, avisos e mudanças antes da distribuição |
| [UxPlay](https://github.com/FDH2/UxPlay/blob/v1.73.7/LICENSE) | GPL versão 3 no arquivo consultado | Não distribuir. Examinar também o pacote de Windows, Bonjour e codecs se escolhido |
| ADB, FFmpeg, bibliotecas, drivers, modelos de interpolação e runtimes | Direitos e opções dependem da versão e do pacote | Não incluir por arrasto. Identificar origem, hash, licença, configuração e condições de redistribuição |

## Estratégia a decidir

- Se distribuir uma adaptação do Mirract, planejar desde o início as obrigações GPL aplicáveis, entrega do código correspondente e avisos. Avaliar cada componente adicional.
- Para produto independente, documentar interfaces e origem de cada implementação. Separar processos é uma escolha de engenharia. Por si só não decide a classificação jurídica, que depende inclusive da forma de integração. [FAQ da GNU](https://www.gnu.org/licenses/gpl-faq.html#MereAggregation).
- A licença MIT cobre os arquivos originais do AceSync. A distribuição de componentes externos permanece em avaliação. Antes de empacotar, revisar o inventário por versão, eventuais mudanças, marcas, direitos de distribuição, licenças de terceiros e dados tratados com apoio especializado.

## Fase 05

O pacote Windows usa NAudio.Wasapi 2.2.1 e NAudio.Core para o mixer, com [aviso MIT](../src/AceSync.Windows/Assets/NAudio-LICENSE.txt). O Mirract e seu FFmpeg são programas externos e não integram a distribuição. O adaptador usa o contrato HTTP. Nenhum código do SDK Python é embarcado.

05E · Vortice.Direct3D11, DirectX e DXGI 3.9.0, Vortice.Mathematics 2.1.0 e SharpGen.Runtime / COM 2.4.2-beta. Avisos MIT em src/AceSync.Windows/Assets e no pacote. O Windows fornece a API de captura.
