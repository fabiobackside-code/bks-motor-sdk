-- Academia: os alunos cadastrados e o treino de cada dia da semana.
CREATE SCHEMA IF NOT EXISTS gym;

CREATE TABLE IF NOT EXISTS gym.student (
    tenant_id      text    NOT NULL,
    transaction_id bigint  NOT NULL,
    name           text    NOT NULL,
    birth_date     date    NOT NULL,
    confirmed      boolean NOT NULL DEFAULT false,
    CONSTRAINT pk_student PRIMARY KEY (tenant_id, transaction_id)
);

CREATE TABLE IF NOT EXISTS gym.workout (
    tenant_id text     NOT NULL,
    weekday   smallint NOT NULL,
    title     text     NOT NULL,
    exercises text[]   NOT NULL,
    CONSTRAINT pk_workout PRIMARY KEY (tenant_id, weekday),
    CONSTRAINT ck_workout_weekday CHECK (weekday BETWEEN 1 AND 7)
);

COMMENT ON SCHEMA gym IS 'Domínio da academia da API de exemplo.';
COMMENT ON TABLE gym.student IS 'Aluno cadastrado pela spt_student_create.';
COMMENT ON COLUMN gym.student.tenant_id IS 'Tenant dono do aluno.';
COMMENT ON COLUMN gym.student.transaction_id IS 'Transação que cadastrou o aluno.';
COMMENT ON COLUMN gym.student.name IS 'Nome do aluno.';
COMMENT ON COLUMN gym.student.birth_date IS 'Data de nascimento do aluno.';
COMMENT ON COLUMN gym.student.confirmed IS 'Se o Confirm já efetivou o cadastro.';
COMMENT ON TABLE gym.workout IS 'Treino de cada dia da semana.';
COMMENT ON COLUMN gym.workout.tenant_id IS 'Tenant dono do treino.';
COMMENT ON COLUMN gym.workout.weekday IS 'Dia da semana, de 1, segunda, a 7, domingo.';
COMMENT ON COLUMN gym.workout.title IS 'Nome do treino.';
COMMENT ON COLUMN gym.workout.exercises IS 'Exercícios do treino, na ordem.';
