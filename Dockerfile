# === ЭТАП 1: Сборка и тестирование ===
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Копируем весь код проекта в папку /src внутри контейнера
COPY . .

# Скачиваем все NuGet-пакеты
RUN dotnet restore

# Прогоняем юнит-тесты (если хоть один упадёт — образ не соберётся)
RUN dotnet test --no-restore

# Компилируем API в Release-режиме и складываем результат в /app/publish
RUN dotnet publish DeliveryApp.API/DeliveryApp.API.csproj -c Release -o /app/publish --no-restore

# === ЭТАП 2: Финальный лёгкий образ для запуска ===
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Забираем только готовые скомпилированные файлы из первого этапа
COPY --from=build /app/publish .

# Сообщаем Docker, что приложение слушает 8080 порт
EXPOSE 8080

# Команда, которая запустится при старте контейнера
ENTRYPOINT ["dotnet", "DeliveryApp.API.dll"]