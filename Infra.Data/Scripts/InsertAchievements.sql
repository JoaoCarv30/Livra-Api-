-- IDs fixos permitem executar o script novamente sem duplicar as conquistas.
INSERT INTO "Achievement" ("Id", "Name", "Description", "SkillLevel")
VALUES
    ('57d3bea7-54af-443d-86db-27fd47b81f01', 'Primeiro capítulo', 'Registre sua primeira sessão de leitura.', 'Bronze'),
    ('57d3bea7-54af-443d-86db-27fd47b81f02', 'Primeira estante', 'Adicione 5 livros à sua biblioteca.', 'Bronze'),
    ('57d3bea7-54af-443d-86db-27fd47b81f03', 'Da capa à contracapa', 'Termine seu primeiro livro.', 'Silver'),
    ('57d3bea7-54af-443d-86db-27fd47b81f04', 'Voz de leitor', 'Publique sua primeira resenha.', 'Silver'),
    ('57d3bea7-54af-443d-86db-27fd47b81f05', 'Semana literária', 'Leia por 7 dias consecutivos.', 'Gold'),
    ('57d3bea7-54af-443d-86db-27fd47b81f06', 'Devorador de livros', 'Termine 10 livros diferentes.', 'Gold'),
    ('57d3bea7-54af-443d-86db-27fd47b81f07', 'Leitura diária', 'Leia por 30 dias consecutivos.', 'Platinum'),
    ('57d3bea7-54af-443d-86db-27fd47b81f08', 'Clube dos 25', 'Termine 25 livros diferentes.', 'Platinum'),
    ('57d3bea7-54af-443d-86db-27fd47b81f09', 'Meia centena', 'Termine 50 livros diferentes.', 'Diamond'),
    ('57d3bea7-54af-443d-86db-27fd47b81f10', 'Crítico literário', 'Publique resenhas de 25 livros diferentes.', 'Diamond'),
    ('57d3bea7-54af-443d-86db-27fd47b81f11', 'Biblioteca lendária', 'Termine 100 livros diferentes.', 'Legendary'),
    ('57d3bea7-54af-443d-86db-27fd47b81f12', 'Um ano de histórias', 'Leia por 365 dias consecutivos.', 'Legendary')
ON CONFLICT ("Id") DO NOTHING;
