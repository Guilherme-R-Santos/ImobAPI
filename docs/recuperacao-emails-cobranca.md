# Recuperação dos jobs de e-mail de cobrança

Aplique as migrações antes de habilitar o serviço. Todas as instâncias devem compartilhar o mesmo SQL Server, fuso, horário e opções. A tabela `ProgressosEmailCobranca` guarda a última referência concluída por tipo; não a apague em reinícios normais. Os jobs usam datas locais no fuso configurado: vencimento diariamente e mensal no dia 1, a partir de `HoraEnvio`. Na volta, verificam períodos anteriores mesmo antes do horário de hoje. O período corrente continua sendo verificado a cada minuto no dia agendado, para incluir cobranças criadas posteriormente.

Na primeira ativação de cada tipo, períodos anteriores não são recuperados automaticamente: o diário começa hoje e o mensal começa no mês atual somente se iniciado no dia 1. Para recuperação histórica deliberada, ajuste o cursor apenas após avaliar período, limites e registros de envio; nunca exclua registros de `EnviosCobrancaEmail` sem reconciliação operacional. Desabilitar e depois reabilitar preserva o cursor e permite recuperar a janela configurada. Alterar fuso ou horário com jobs ativos pode mudar referências; interrompa todas as instâncias e planeje a alteração.

Opções na seção `EmailCobranca` (além das opções de conexão e texto existentes):

| Opção | Padrão | Faixa | Efeito |
| --- | ---: | ---: | --- |
| `DiasMaximosRecuperacao` | 30 | 0–366 | Janela inclusiva, em dias locais, para a data agendada do período; referências anteriores são descartadas com aviso e não retomadas automaticamente. |
| `MaxPeriodosPorVerificacao` | 31 | 1–366 | Máximo de períodos atrasados por verificação de um minuto, por instância e tipo. O período corrente ainda pode ser verificado adicionalmente. |
| `DiasAposVencimento` | 0 | 0–366 | Idade máxima da data de vencimento em dias locais no momento do envio. Zero não envia cobranças com vencimento anterior a hoje, inclusive na recuperação mensal. |

Por padrão, períodos diários perdidos são reconhecidos, mas não enviam cobranças já vencidas. Aumentar `DiasAposVencimento` é uma decisão operacional explícita: revise antes o texto de lembrete de vencimento e a adequação de enviar mensagens atrasadas. No mensal recuperado só entram cobranças do mês de referência ainda dentro desse limite. Uma cobrança deve continuar ativa, não paga e com status `PENDING`; o estado é consultado novamente imediatamente antes do envio. Ainda existe uma janela entre essa consulta e o SMTP: pagamento ou inativação concorrente nesse intervalo não pode ser atomicamente coordenado com o servidor de e-mail.

A restrição única por cobrança, tipo e referência reserva o envio antes de chamar SMTP, inclusive entre instâncias. `EmEnvio` e `FalhaOuIncerto` nunca são reenviados automaticamente: interrupções ou falhas exigem conferência manual do provedor e reconciliação antes de qualquer reenvio. Se uma instância cair, o cursor não avançado é retomado; registros já reservados continuam protegidos. Dados inválidos (cliente, e-mail ou link) são ignorados com aviso; depois que um período histórico é concluído eles não são automaticamente reprocessados. A política não garante entrega, apenas evita repetição automática de uma tentativa incerta.

O limite de períodos não limita o número de cobranças nem a taxa SMTP dentro de um período; dimensione a janela, monitore logs e respeite os limites do provedor. Instâncias simultâneas podem trabalhar no mesmo período, mas a reserva única impede repetição automática. Monitore avisos de descarte, falhas/resultado incerto e cursores atrasados; planeje eventual intervenção com o serviço parado e backup.

Para os testes SQL isolados, configure `EMAIL_TEST_SQL` com uma conexão a uma instância de testes cujo usuário possa criar/excluir bancos. O teste cria um banco com nome aleatório `ImobEmailTest_*`, aplica migrações e o exclui ao terminar; não use o banco de produção. Exemplo: `dotnet test tests\EmailRecuperacao.Tests\EmailRecuperacao.Tests.csproj`.
