# TournamentAPI

\# Tournament Manager API (GraphQL + SQLite)



System do zarządzania turniejami pucharowymi (single-elimination) dla 8 zawodników, stworzony w technologii ASP.NET Core i HotChocolate.



\##Kluczowe funkcjonalności

\- \*\*Trwała baza danych\*\*: Wykorzystanie \*\*SQLite\*\* (plik `tournament.db` dołączony do repozytorium).

\- \*\*Logika pucharowa\*\*: Automatyczne generowanie kolejnych rund (półfinały, finał) po rozstrzygnięciu meczów.

\- \*\*Bezpieczeństwo\*\*: Autoryzacja \*\*JWT Bearer\*\*.

\- \*\*User Context\*\*: Zapytanie `myMatches` rozpoznaje zalogowanego gracza bez podawania jego ID.



\##



W dołączonej bazie danych znajduje się już przygotowany turniej dla 8 osób z częściowo rozegranymi meczami. Aby przetestować pełną funkcjonalność:



1\. \*\*Uwierzytelnianie\*\*:

&nbsp;  - Wykonaj mutację `login` (email: `u1@test.pl`, hasło: `Haslo123!`). pozostali uzytkownicy mają adresy u2,u3 itd. hasło to samo dla kazdego.

&nbsp;  - Skopiuj otrzymany \*\*token\*\*.

&nbsp;  - W Banana Cake Pop przejdź do zakładki \*\*Authorization\*\*, wybierz \*\*Bearer\*\* i wklej token.



2\. \*\*Testowanie logiki\*\*:

&nbsp;  - Sprawdź drabinkę: `query { tournaments { bracket { matches { id round player1 { firstName } player2 { firstName } winner { firstName } } } } }`.

&nbsp;  - Rozegraj finał: `mutation { play(matchId: 11, winnerId: "ID\_ZWYCIEZCY") { round winner { firstName } } }`.

&nbsp;  - Zakończ turniej: `mutation { finishTournament(tournamentId: 2) { status } }`.



3\. \*\*Moje Mecze\*\*:

&nbsp;  - Jako zalogowany gracz wykonaj `query { myMatches { round player1 { firstName } player2 { firstName } } }`, aby zobaczyć mecze przypisane tylko do Twojego konta.



\##  Uruchomienie

1\. Pobierz repozytorium.

2\. Uruchom projekt w Visual Studio (F5).

3\. API dostępne pod adresem: `https://localhost:PORT/graphql`.

