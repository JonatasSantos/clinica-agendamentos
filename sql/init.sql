create extension if not exists "uuid-ossp";

create table if not exists patients (
    id uuid primary key,
    name varchar(150) not null,
    document varchar(40) not null,
    created_at timestamp not null
);

create table if not exists professionals (
    id uuid primary key,
    name varchar(150) not null,
    specialty varchar(120) not null,
    created_at timestamp not null
);

create table if not exists appointments (
    id uuid primary key,
    patient_id uuid not null references patients(id),
    professional_id uuid not null references professionals(id),
    starts_at timestamp not null,
    ends_at timestamp not null,
    created_at timestamp not null
);

create unique index if not exists ux_professional_schedule
    on appointments (professional_id, starts_at);

create table if not exists users (
    id uuid primary key,
    username varchar(80) not null unique,
    password_hash varchar(200) not null,
    created_at timestamp not null
);

create table if not exists refresh_tokens (
    id uuid primary key,
    user_id uuid not null references users(id),
    token varchar(500) not null unique,
    expires_at timestamp not null,
    created_at timestamp not null,
    revoked_at timestamp null
);

create index if not exists ix_refresh_tokens_user_id on refresh_tokens(user_id);

insert into users (id, username, password_hash, created_at)
values (
    '11111111-1111-1111-1111-111111111111',
    'admin',
    '240BE518FABD2724DDB6F04EEB1DA5967448D7E831C08C8FA822809F74C720A9',
    now()
)
on conflict (username) do nothing;
