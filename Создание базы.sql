CREATE DATABASE IF NOT EXISTS rpg_sheet_builder CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE rpg_sheet_builder;

CREATE TABLE Users (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(100) NOT NULL,
    Email VARCHAR(255) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE Templates (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Title VARCHAR(100) NOT NULL,
    Description TEXT,
    AuthorId INT,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (AuthorId) REFERENCES Users(Id) ON DELETE CASCADE
);

CREATE TABLE ElementTypes (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(50) NOT NULL,
    Description TEXT,
    DefaultWidth INT DEFAULT 100,
    DefaultHeight INT DEFAULT 30,
    DefaultProperties JSON
);

CREATE TABLE TemplateElements (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    TemplateId INT NOT NULL,
    ElementTypeId INT NOT NULL,
    X INT DEFAULT 0,
    Y INT DEFAULT 0,
    Width INT,
    Height INT,
    Properties JSON,
    FOREIGN KEY (TemplateId) REFERENCES Templates(Id) ON DELETE CASCADE,
    FOREIGN KEY (ElementTypeId) REFERENCES ElementTypes(Id) ON DELETE RESTRICT
);

CREATE TABLE CharacterSheets (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Title VARCHAR(100) NOT NULL,
    TemplateId INT,
    OwnerId INT,
    Data JSON,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (TemplateId) REFERENCES Templates(Id) ON DELETE SET NULL,
    FOREIGN KEY (OwnerId) REFERENCES Users(Id) ON DELETE CASCADE
);

INSERT INTO ElementTypes (Id, Name, Description, DefaultWidth, DefaultHeight, DefaultProperties) VALUES 
(1, 'Заголовок', 'Поле с текстом, который игроки не могут изменить', 200, 40, '{
  "text": "Новый заголовок",
  "fontSize": 18,
  "bold": true,
  "align": "left",
  "color": "#2C1810"
}'),

(2, 'Текстовое поле', 'Поле для текста игроков', 150, 35, '{
  "label": "Текстовое поле",
  "placeholder": "Введите текст...",
  "maxLength": 100,
  "multiline": false,
  "required": false
}'),

(3, 'Изображение', 'Загрузка изображения определенного размера', 120, 120, '{
  "label": "Изображение",
  "maxSize": 2048,
  "allowedFormats": ["jpg", "png", "gif"],
  "aspectRatio": "1:1",
  "required": false
}'),

(4, 'Таблица', 'Таблица, в которую вы можете разместить любой из других представленных блоков', 300, 150, '{
  "rows": 2,
  "columns": 2,
  "cells": [
    {"id": "cell_1", "type": "text", "label": "Ячейка 1"},
    {"id": "cell_2", "type": "text", "label": "Ячейка 2"},
    {"id": "cell_3", "type": "text", "label": "Ячейка 3"},
    {"id": "cell_4", "type": "text", "label": "Ячейка 4"}
  ],
  "borderWidth": 1,
  "showHeaders": false
}'),

(5, 'Флажок', 'Имеет два состояния - вкл и выкл', 120, 25, '{
  "label": "Новый флажок",
  "checked": false,
  "valueTrue": "Да",
  "valueFalse": "Нет"
}'),

(6, 'Переключатель', 'Позволяет переключаться между вариантами', 200, 35, '{
  "label": "Переключатель",
  "options": ["Вариант 1", "Вариант 2"],
  "defaultIndex": 0,
  "layout": "horizontal"
}'),

(7, 'Выпадающий список', 'Выбор из заготовленных заранее вариантов', 180, 35, '{
  "label": "Выпадающий список",
  "options": ["Вариант 1", "Вариант 2", "Вариант 3"],
  "defaultOption": "Вариант 1",
  "allowCustom": false
}'),

(8, 'Слайдер', 'Показывает ваше состояние (диапазон вы устанавливаете сами)', 200, 50, '{
  "label": "Слайдер",
  "min": 0,
  "max": 100,
  "step": 1,
  "defaultValue": 50,
  "showValue": true,
  "showTicks": false
}');