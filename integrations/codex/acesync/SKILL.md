---
name: acesync
description: Use quando o usuário solicitar uma sessão do AceSync com iPhone 16 por USB, diagnóstico de integração com Mirract ou passagem do controle manual do Estúdio para um agente. Para homologação física detalhada, combine com iphone-testing se instalada.
---

# AceSync · sessão assistida

O Estúdio 0.5 é cliente da API local do Mirract. O servidor MCP existente se chama mirract. Não há outro servidor embutido. A skill orienta o procedimento, sem conceder permissões.

1. Delimite o aparelho, o aplicativo e a tarefa autorizados. Se o objetivo for só consultar conexão, não capture a tela. Liste ferramentas presentes, use list_devices e identifique a fonte USB do único iPhone 16 autorizado. Não exponha ID, tokens ou respostas brutas. Em ambiguidade, pare e esclareça.
2. Confirme online, capturing e controlAvailable. Se a captura estiver parada, oriente o proprietário a iniciar a transmissão no Mirract. O transporte dos comandos pode ser WirelessDirect mesmo com imagem por USB. Valores de bateria ausentes são desconhecidos.
3. Para controle, peça que o Estúdio esteja em Observar. Não tente substituir uma reserva ocupada. Adquira uma reserva exclusiva curta com acquire_control somente para a tarefa pedida. Em finally, use release_control, inclusive ao encontrar erro, trocar de alvo ou aguardar o proprietário.
4. Com tela neutra autorizada, observe screenshot, geometryVersion e o efeito real após cada ação. Em mudança de geometria, descarte coordenadas e renove a sessão. Nunca repita um toque ou envio de resultado incerto sem nova inspeção. Uma imagem estável não prova que o efeito ocorreu.
5. Pare ao encontrar dados pessoais, outro app, bloqueio, código, credencial ou pedido de permissão. Não salve capturas sem autorização. A lista de abertura de apps não restringe a navegação do aparelho. Não faça compras, publicações ou alterações persistentes sem escopo explícito.
6. Para digitar, confirme foco, uso de dados de teste e autorização de substituição do clipboard antes de type_text, smart_type ou paste_text. Em caso de permissão de colagem, devolva o controle ao proprietário. Não leia a área de transferência. Verifique o resultado no destino.
7. Relate o transporte, efeito verificado, limites e liberação. F9 no Estúdio libera apenas a reserva manual local. Para interromper outro cliente, use Reclaim device control no próprio Mirract. Não altere o servidor, permissões ou as demais skills para prosseguir.
