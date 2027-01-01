# Controle de Cargas

Sistema web para calcular frete, registrar encomendas e acompanhar a entrega. Feito com **C# / .NET 10**, **SQL Server** e **React com TypeScript**.

![Lista de encomendas com totais, filtros e status](docs/lista.png)

O tema vem da minha experiência com sistemas de transporte de cargas. O código foi escrito do zero para este projeto. Os dados, as tarifas e as empresas são fictícios.

## Como rodar

Com o Docker instalado:

```bash
docker compose up --build
```

- Sistema: http://localhost:8080
- Documentação da API: http://localhost:5062/docs

O banco é criado na primeira execução, com algumas encomendas de exemplo.

Para desenvolver, com o .NET 10 SDK e o Node 22:

```bash
docker compose up banco -d
dotnet run --project api/src/Cargas.Api
cd web && npm install && npm run dev   # em outro terminal: http://localhost:5173
```

## Regras de negócio

- **Peso cubado:** o frete usa o maior valor entre o peso real e o peso cubado (300 kg por m³).
- **Tarifa por distância:** mesma UF, mesma região ou outra região, cada uma com valor mínimo e prazo próprios. O ad valorem de 0,3% cobre o risco da mercadoria.
- **Prazo em dias úteis:** pula fins de semana. Feriados ainda não são considerados.
- **Status em ordem:** uma encomenda não pode ser entregue sem ter saído para entrega, nem cancelada depois de despachada. Entrega sem sucesso e cancelamento exigem um motivo.

## Decisões técnicas

| Decisão | Motivo |
| --- | --- |
| Regras em um projeto sem dependências (`Cargas.Dominio`) | Os testes das regras rodam em milissegundos, sem banco nem HTTP. |
| A API devolve os próximos status permitidos | A tela só oferece opções válidas, e a regra existe em um lugar só. |
| `rowversion` na encomenda | Se duas pessoas alterarem a mesma encomenda ao mesmo tempo, a segunda recebe um erro 409 em vez de sobrescrever a primeira. |
| Índice por status e prazo, com o frete incluído | Atende ao painel e aos filtros sem ler a tabela inteira. |
| Frete gravado no registro | Uma mudança na tabela de preços não altera encomendas antigas. |
| Filtros guardados na URL | O link da lista filtrada pode ser compartilhado. |

## Testes

```bash
cd api && dotnet test   # 15 testes de regras e 7 de integração
cd web && npm test      # 3 testes de tela
```

Os testes de integração sobem um SQL Server real com Testcontainers, por isso precisam do Docker.

## Estrutura

```
api/src/Cargas.Dominio    regras de negócio
api/src/Cargas.Api        endpoints, banco de dados e migrações
api/tests/Cargas.Testes   testes de regras e de integração
web/src                   telas em React
```

## Próximos passos

- Login e perfis de acesso. Hoje a API é aberta, então o projeto não deve ser publicado na internet como está.
- Calendário de feriados no cálculo do prazo.
- Tabela de tarifas editável.

Desenvolvido com apoio de IA generativa.
