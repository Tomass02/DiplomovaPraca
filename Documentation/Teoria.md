# Teoretické východiská

## 1 Vyhľadávanie údajov v informačných systémoch

### 1.1 Údaje a vyhľadávacie požiadavky

Vyhľadávanie údajov predstavuje proces výberu informácií z množiny
uložených záznamov podľa podmienok vyjadrených používateľom alebo
aplikáciou. Vstupom je dotaz, ktorý určuje požadované hodnoty, ich
vzájomné vzťahy a prípadne aj spôsob usporiadania výstupu. Výsledkom
môže byť jeden záznam, viacero záznamov alebo prázdna množina.
Vyhľadávanie sa pritom nemusí obmedzovať na jedinú tabuľku či úložisko:
údaje o jednom subjekte môžu byť rozdelené medzi viacero súvisiacich
záznamov [1] [6].

V systéme spravovania klientov môžu vyhľadávacie kritériá zahŕňať
identifikátor klienta, meno, adresu alebo kontaktný údaj. Jednotlivé
atribúty majú odlišný charakter. Identifikátor môže predstavovať
jednoznačný kľúč, zatiaľ čo meno alebo názov ulice sa môžu vyskytovať
pri viacerých osobách. Jeden klient môže mať aj viac kontaktov alebo
adries, takže vyhľadanie zhody v súvisiacom údaji ešte samo osebe
neurčuje, koľko klientov bude vo výsledku.

Z hľadiska reprezentácie možno pracovať so štruktúrovanými údajmi,
ktorých význam určuje schéma, aj s textom, ktorého vnútorná štruktúra
nie je vopred rovnaká pri každom zázname. Relačné databázy podporujú
dotazovanie nad stĺpcami tabuliek; textové vyhľadávanie sa môže
realizovať v databáze alebo v samostatnom vyhľadávacom systéme. Spôsob
uloženia a spracovania preto závisí od povahy údajov a požadovaného
významu dotazu [5] [6].

### 1.2 Typy zhody a kombinovanie kritérií

Pri **presnej zhode** sa vyhľadáva hodnota zodpovedajúca zadanej
hodnote podľa definovaných pravidiel porovnávania. Takýto spôsob je
typický pre identifikátory. Pri **prefixovej zhode** sa porovnáva
začiatok hodnoty; pri vyhľadávaní podreťazca sa zadaný reťazec môže
nachádzať aj uprostred hodnoty. Ide o rozdielne podmienky: text
„hrad“ je podreťazcom slova „záhrada“, ale nie je jeho prefixom.
Presný význam zhody závisí aj od toho, či sa porovnanie vykonáva nad
pôvodnou alebo normalizovanou hodnotou.

Fulltextové vyhľadávanie vychádza z rozkladu textu na vyhľadateľné
jednotky, ktoré možno porovnávať s jednotkami získanými z dotazu.
Podľa zvoleného postupu môže zohľadňovať jednotlivé slová, frázy
alebo varianty slov. Približné vyhľadávanie umožňuje hľadať aj
podobné výrazy, napríklad pri niektorých preklepoch. Tieto operácie
nie sú totožné s porovnaním celého identifikátora a môžu vytvoriť
odlišnú množinu výsledkov [2, s. 9–11] [6].

Pri viacerých kritériách je podstatný ich logický vzťah. Operátor
`AND` vyžaduje súčasné splnenie podmienok, zatiaľ čo `OR` zahrnie
záznamy, ktoré spĺňajú aspoň jednu z nich. Operátor `NOT` výslednú
množinu obmedzuje vylúčením zodpovedajúcich záznamov. Rovnako je
potrebné určiť význam nezadanej alebo neznámej hodnoty, pretože
nevyplnený filter nemusí znamenať požiadavku na vyhľadanie prázdnej
hodnoty [6].

Súčasťou vyhľadávacej požiadavky môže byť aj radenie a stránkovanie.
Radenie určuje poradie záznamov podľa vybraných vlastností alebo podľa
skóre zhody. Stránkovanie rozdeľuje výstup na menšie časti. Ak má byť
poradie jednoznačné aj pri zhodných hodnotách použitého atribútu,
môže sa doplniť ďalší, jednoznačnejší kľúč. Pri priebežných zmenách
údajov však jednotlivé stránky nemusia automaticky predstavovať
rovnaký stav úložiska.

### 1.3 Normalizácia a význam kvality údajov

Údaje s rovnakým vecným významom môžu byť zapísané rôzne. Rozdiely sa
môžu týkať veľkosti písmen, diakritiky, medzier alebo oddeľovacích
znakov. Normalizácia vytvára porovnávaciu reprezentáciu podľa vopred
určených pravidiel. Pôvodná hodnota a hodnota použitá na vyhľadávanie
pritom nemusia byť totožné: pôvodný zápis možno zachovať na zobrazenie
a normalizovaný tvar použiť ako pomocnú vyhľadávaciu hodnotu [2, s. 5–7].

Odstránenie rozdielov v zápise mení význam porovnávania. Napríklad
ignorovanie diakritiky môže spojiť aj výrazy, ktoré sa v pôvodnom
zápise líšia. Pri identifikátoroch môže mať význam aj úvodná nula
alebo oddeľovací znak. Pravidlá normalizácie preto nemožno bez
rozlíšenia prenášať medzi menom, adresou a identifikátorom.
Podstatná je aj zhoda pravidiel použitých pri ukladaní vyhľadávacej
reprezentácie a pri spracovaní dotazu [10] [25].

V databázovom prostredí porovnávanie textu ovplyvňuje nastavenie
kolácie (*collation*). Kolácia okrem iného určuje pravidlá radenia
a citlivosť na veľkosť písmen či diakritiku. Vo vyhľadávacom systéme
môžu podobné vlastnosti závisieť od mapovania poľa a jeho analyzátora
alebo normalizátora. Rovnaký vstupný reťazec sa preto môže pri
odlišných pravidlách porovnania správať rozdielne [10] [21].

## 2 Relačné databázy a vyhľadávanie v SQL Serveri

### 2.1 Relačný model a spracovanie dotazov

Relačný model opisuje údaje prostredníctvom relácií a operácií nad
nimi. V databázovej praxi sa údaje spravidla sprístupňujú pomocou
tabuliek, ktorých stĺpce vyjadrujú atribúty a riadky predstavujú
uložené záznamy. Primárny kľúč identifikuje záznam v rámci tabuľky;
vzťahy medzi tabuľkami možno vyjadriť aj pomocou cudzích kľúčov.
Logická organizácia údajov je oddelená od konkrétnej fyzickej
reprezentácie, akou je napríklad spôsob uloženia stránok na disku [1].

Jazyk SQL umožňuje vyjadriť požiadavku na údaje pomocou výberu
stĺpcov, podmienok a operácií nad tabuľkami. Spojenie (*join*) pracuje
so záznamami z viacerých tabuliek na základe vzťahu medzi ich
hodnotami. Ak je s jedným klientom spojených viacero adries alebo
kontaktov, spojenie môže vytvoriť viac riadkov pre toho istého
klienta. To, či sa takéto riadky zobrazia samostatne alebo sa
zoskupia, vyplýva zo špecifikácie dotazu a požadovaného výsledku.

SQL Server spracúva dotaz prostredníctvom databázového jadra. Pri jeho
spracovaní sa posudzuje logická podoba požiadavky a vytvára sa
vykonávací plán pozostávajúci z fyzických operátorov. Plán môže
obsahovať napríklad prístup k tabuľke alebo indexu, spojenie,
filtrovanie a radenie. Spôsob vykonania nie je daný iba poradím,
v akom sú podmienky zapísané v texte dotazu [14].

### 2.2 Databázové indexy

Databázový index je pomocná štruktúra priradená k tabuľke alebo
pohľadu. Obsahuje kľúče odvodené z hodnôt jedného alebo viacerých
stĺpcov a umožňuje databázovému jadru pristupovať k zodpovedajúcim
záznamom aj inak než postupným prechádzaním celej tabuľky. Index
nemení logický význam údajov; predstavuje ďalšiu fyzickú
reprezentáciu, ktorú je potrebné udržiavať pri zmenách údajov [13].

Bežné riadkovo orientované indexy (*rowstore indexes*) v SQL Serveri
používajú stromovú štruktúru typu B+. Jej koreňové a vnútorné stránky
usmerňujú vyhľadávanie podľa usporiadaných kľúčov. Na listovej úrovni
sa nachádzajú údaje alebo informácie potrebné na ich lokalizáciu.
Usporiadanie kľúčov je významné nielen pri hľadaní konkrétnej
hodnoty, ale aj pri podmienkach nad rozsahom hodnôt [13].

**Zoskupený index** (*clustered index*) určuje logické usporiadanie
riadkovo uložených údajov tabuľky podľa svojho kľúča; jeho listová
úroveň obsahuje dátové riadky. Toto usporiadanie samo osebe
nezaručuje poradie výsledkov dotazu ani fyzickú súvislosť stránok
na disku. Tabuľka môže mať jeden zoskupený index. Tabuľka bez neho
sa označuje ako *heap*. **Nezoskupený index**
(*nonclustered index*) má samostatnú štruktúru s indexovými kľúčmi
a lokalizátorom príslušného riadku. Podoba lokalizátora závisí od
toho, či je zdrojová tabuľka organizovaná ako heap alebo má zoskupený
index [13].

Index môže mať zložený kľúč z viacerých stĺpcov. Ich poradie určuje,
ako sú kľúče usporiadané, a tým súvisí s druhmi podmienok, ktoré môže
index podporiť. Nezoskupený index môže okrem kľúčových stĺpcov
obsahovať aj ďalšie zahrnuté stĺpce. Ak index poskytuje všetky údaje
potrebné pre konkrétny dotaz, označuje sa pre tento dotaz ako
pokrývajúci index (*covering index*) [13].

### 2.3 Vykonávací plán a vlastnosti dotazu

Optimalizátor pri výbere vykonávacieho plánu pracuje s dostupnými
indexmi, štatistikami a odhadmi počtu riadkov. Jednou z vlastností
podmienky je jej selektivita, teda rozsah, v akom obmedzuje množinu
zodpovedajúcich údajov. Podmienka, ktorej vyhovuje malá časť riadkov,
sa z tohto hľadiska správa inak než podmienka zahrnujúca veľkú časť
tabuľky [13] [14].

Pri prístupe označovanom ako *index seek* sa pomocou kľúča vyhľadáva
príslušná časť indexu. Pri *index scan* sa prechádza väčšia časť alebo
celý index. Samotná prítomnosť indexu neznamená, že ho optimalizátor
musí použiť pri každom dotaze. Rozhodovanie súvisí s odhadovaným
počtom výsledkov, potrebnými stĺpcami, podobou podmienok a ďalšími
časťami plánu [13] [14].

Podmienka, ktorú možno použiť pri vyhľadávaní pomocou indexu, sa
označuje ako *SARGable*. Možnosť takéhoto prístupu ovplyvňuje podoba
výrazu, použité dátové typy aj dostupný index. Pri textovom
vyhľadávaní majú rozdielny charakter podmienky nad presnou hodnotou,
začiatkom reťazca a ľubovoľným podreťazcom. Konkrétny plán závisí od
celého dotazu a databázového prostredia [13].

Indexy zároveň predstavujú ďalšie štruktúry uložené spolu s údajmi.
Pri vložení, zmene alebo odstránení riadku sa môžu meniť aj príslušné
indexové položky. Počet indexov, šírka ich kľúčov a zahrnuté stĺpce
preto súvisia aj s nárokmi na úložisko a spracovanie zápisov [13].

### 2.4 Transakcie a súbežný prístup

Transakcia zoskupuje operácie do logickej jednotky práce. Vlastnosť
atomicity vyjadruje, že transakcia sa posudzuje ako celok; trvácnosť
sa týka zachovania potvrdených zmien. Izolácia opisuje vzájomné
ovplyvňovanie súbežne vykonávaných transakcií a konzistencia v rámci
ACID súvisí so zachovaním platných pravidiel údajov pri prechode
medzi stavmi databázy.

SQL Server pri súbežnom prístupe používa okrem iného mechanizmy
uzamykania a verzovania riadkov. Dostupnosť starších verzií a rozsah
vzájomného blokovania závisia od nastavenej úrovne izolácie
a konkrétneho spôsobu spracovania. Pojem konzistencie v ACID nie je
totožný s otázkou, či už každá externá replika alebo vyhľadávací
index obsahuje poslednú potvrdenú zmenu [15] [27].

### 2.5 Fulltextové vyhľadávanie v SQL Serveri

Relačná databáza nemusí pracovať iba s presným porovnávaním hodnôt.
SQL Server poskytuje voliteľnú súčasť Full-Text Search, ktorá
umožňuje vytvárať fulltextové indexy nad vybranými stĺpcami tabuľky.
Pri spracovaní textu sa využívajú aj jazykové pravidlá priradené
k indexovanému stĺpcu [11].

Fulltextové podmienky sa od bežného porovnania celého reťazca líšia
tým, že pracujú so slovami, frázami alebo ich jazykovými tvarmi.
SQL Server poskytuje na formulovanie takýchto požiadaviek napríklad
predikáty `CONTAINS` a `FREETEXT`. Dostupnosť tejto funkcie
v konkrétnom prostredí závisí od inštalácie a konfigurácie;
existencia databázy SQL Server sama osebe neznamená, že je
fulltextový index pre daný stĺpec vytvorený [11].

## 3 Princípy textového vyhľadávania

### 3.1 Dokument, termín a invertovaný index

Vo vyhľadávaní informácií sa jednotka, nad ktorou sa vykonáva
vyhľadávanie, často označuje ako **dokument**. Dokument môže
predstavovať celý text, jeho časť alebo štruktúrovaný záznam s viacerými
poľami. Kolekciu tvoria dokumenty, ktoré systém sprístupňuje na
vyhľadávanie. Pri indexovaní sa z obsahu dokumentov vytvárajú
**termíny**, ktoré slúžia ako základ porovnávania s dotazom [6].

Invertovaný index spája termín so zoznamom identifikátorov dokumentov,
v ktorých sa termín nachádza. Skladá sa zo slovníka termínov
a zodpovedajúcich zoznamov výskytov (*postings lists*). Podľa typu
indexu môžu tieto zoznamy obsahovať aj ďalšie informácie, napríklad
počet výskytov alebo pozície termínu v dokumente. Dokument sa tak
nevyhľadáva iba podľa svojho identifikátora; systém dokáže prejsť aj
od požadovaného termínu k dokumentom, ktoré ho obsahujú [2, s. 7–8] [6].

**Tabuľka 3.1 – Ilustračný príklad invertovaného indexu
(vlastné spracovanie podľa [6])**

| Termín | Identifikátory dokumentov |
|---|---|
| `dubova` | D1, D2 |
| `namestie` | D2 |
| `ulica` | D1, D3 |
| `zelena` | D3 |

Tabuľka predstavuje jednoduchý príklad s umelo vytvorenými hodnotami.
Dotaz `dubova AND ulica` možno vyhodnotiť ako prienik zoznamov
prislúchajúcich k obom termínom; v príklade ide o dokument D1. Pri
operátore `OR` sa namiesto prieniku pracuje so zjednotením. Takýto
príklad opisuje logiku vyhľadávania, nie konkrétnu implementáciu
produkčného systému [6].

### 3.2 Analýza a normalizácia textu

Text pred uložením do indexu môže prejsť viacerými krokmi analýzy.
Znakové filtre upravujú vstupný prúd znakov, napríklad odstraňovaním
alebo nahrádzaním určitých znakov. Tokenizátor rozdeľuje vstup na
tokeny; token môže predstavovať slovo, jeho časť alebo inú jednotku
podľa použitého pravidla. Následné filtre tokenov môžu zmeniť ich
podobu, odstrániť ich alebo vytvoriť ďalšie termíny [2, s. 3–4] [25].

Jednou z úprav je prevod na malé písmená alebo zjednotenie určitých
znakových variantov. Pri jazykovom spracovaní možno použiť aj
stemming, pri ktorom sa slová zjednodušujú na spoločný základ.
Lematizácia sa usiluje určiť základný slovníkový tvar na základe
jazykových pravidiel. Tieto postupy nie sú vzájomne totožné a ich
použitie závisí od jazyka, dát a požadovanej vyhľadávacej sémantiky
[2, s. 5–7] [25].

Analýza môže pracovať aj so zoznamom bežných slov alebo so synonymami.
Takéto úpravy však nie sú povinnou súčasťou každého vyhľadávania.
Pri krátkych menách, adresách a identifikátoroch môže odstránenie
časti hodnoty alebo zlučovanie výrazov zmeniť význam zhody. Dôležité
je preto rozlišovať, aké úpravy sa vykonávajú pri indexovaní a aké
pri spracovaní konkrétneho dotazu [6] [25].

### 3.3 Vyhľadávanie, frázy a radenie

Pri spracovaní textového dotazu systém získava termíny a vyhľadáva
ich v indexe. Ak sa majú nájsť všetky požadované termíny, pracuje sa
s prienikom príslušných zoznamov; pri alternatívach sa uplatňuje
zjednotenie. Frázové vyhľadávanie môže vyžadovať nielen prítomnosť
slov, ale aj ich poradie alebo vzájomnú vzdialenosť. Na tento účel sú
potrebné zodpovedajúce informácie o pozíciách v indexe [6].

Výsledky textového vyhľadávania môžu byť radené podľa miery zhody
s dotazom. Skórovacie modely môžu zohľadňovať napríklad výskyt
termínu v dokumente a jeho rozšírenosť v kolekcii. Konkrétne
hodnotenie závisí od použitého modelu, dotazu a indexovaných údajov.
Naopak, pri filtri nad presným identifikátorom môže byť požiadavkou
iba splnenie podmienky bez výpočtu textovej relevancie [6] [23].

Vyhľadávanie prefixu, podreťazca alebo približnej zhody vyžaduje
odlišnú interpretáciu vstupu než presná zhoda termínu. Približná
zhoda môže pracovať s podobnosťou reťazcov, zatiaľ čo prefixová zhoda
sa zameriava na začiatok hodnoty. Vybraná technika a predspracovanie
textu určujú, ktoré varianty zápisu sú považované za zhodné [2, s. 10–11].

## 4 Vyhľadávací systém OpenSearch

### 4.1 Dokumenty, indexy a uzly

OpenSearch pracuje s dokumentmi reprezentovanými vo formáte JSON.
Dokument obsahuje polia s hodnotami a patrí do indexu, ktorý združuje
súvisiace dokumenty. Mapovanie (*mapping*) určuje typy polí a spôsob,
akým sa majú ich hodnoty spracúvať a indexovať. Index je tak logickou
jednotkou vyhľadávania, zatiaľ čo konkrétna podoba jednotlivých polí
ovplyvňuje dostupné operácie nad nimi [22].

Systém môže tvoriť jeden uzol alebo viacero uzlov zoskupených do
klastra. Index sa delí na primárne časti označované ako *shards*;
k primárnej časti môžu existovať repliky. Uzol prijímajúci dotaz
zabezpečuje smerovanie požiadavky a získanie čiastkových výsledkov
z príslušných častí indexu. Podkladovou knižnicou používanou na
indexovanie a vyhľadávanie je Apache Lucene [22].

### 4.2 Mapovanie polí a textová analýza

Pole typu `text` je určené na spracovanie textu pomocou analyzátora.
Analyzátor môže obsahovať znakové filtre, jeden tokenizátor a filtre
tokenov. Výsledné termíny sa ukladajú do indexovej štruktúry. Pri
textovom dotaze sa vstup môže analyzovať podľa pravidiel príslušného
poľa alebo explicitne zvoleného analyzátora [25].

Pole typu `keyword` sa používa na hodnoty, ktoré sa indexujú ako jeden
termín. Typickými príkladmi sú identifikátory, kódy a ďalšie
štruktúrované hodnoty. Pri predvolenom spracovaní je porovnanie
citlivé na veľkosť písmen; normalizátor môže upraviť výsledný tvar
bez rozdelenia hodnoty na viac tokenov. Konkrétna zhoda preto závisí
od mapovania a použitého dotazu [21].

Tá istá pôvodná hodnota môže byť podľa mapovania sprístupnená vo
viacerých podobách, napríklad ako analyzovaný text aj ako hodnota na
presné porovnávanie. Takéto reprezentácie slúžia rozdielnym
operáciám: textové vyhľadávanie pracuje s termínmi odvodenými z textu,
zatiaľ čo porovnávanie kľúčovej hodnoty pracuje s celým výsledným
termínom [21] [25].

### 4.3 Dotazy a filtre

Dotazy v OpenSearch možno skladať z viacerých podmienok. Logický
dotaz `bool` používa okrem iného časti `must`, `should`, `must_not`
a `filter`. Podmienky `must` sa musia splniť, `must_not` vylučuje
zhody a `filter` určuje podmienky bez príspevku k skóre. Význam
podmienok `should` závisí aj od nastavenia minimálneho počtu zhôd
a od ostatných častí dotazu; ich samotná prítomnosť preto nemusí vždy
znamenať povinnú zhodu aspoň s jednou z nich [19].

V **kontexte dotazu** systém môže určiť skóre vyjadrujúce mieru
zhody dokumentu. V **kontexte filtra** sa zisťuje splnenie podmienky
bez výpočtu jej príspevku ku skóre. Textové kritérium a štruktúrované
obmedzenie možno kombinovať v jednej požiadavke, pričom každá časť
má v dotaze vlastnú úlohu [23].

### 4.4 Indexovanie a viditeľnosť zmien

Prijatie zmeny dokumentu a jej viditeľnosť vo vyhľadávaní nemusia
nastať v tom istom okamihu. OpenSearch sprístupňuje zmeny na
vyhľadávanie pri operácii *refresh*, ktorá vytvára vyhľadateľné
segmenty z príslušných zmien. Aktualizácia môže prebiehať
automaticky podľa konfigurácie alebo ju možno vyvolať explicitne.
Potvrdenie indexovacej operácie preto nemožno všeobecne stotožniť
s okamžitou viditeľnosťou výsledku každého následného dotazu [24].

Dokument je možné pod stabilným identifikátorom vytvoriť, zmeniť
alebo odstrániť. Operácia *upsert* podľa svojej konfigurácie spája
aktualizáciu existujúceho dokumentu s vytvorením dokumentu, ktorý
ešte neexistuje [26]. V systéme používajúcom odvodený index je dôležité
rozlišovať zmenu v zdrojovom úložisku, jej zápis do indexu
a jej sprístupnenie na vyhľadávanie [22] [24].

### 4.5 Prenos údajov pomocou nástroja Logstash

Logstash je nástroj na spracovanie dátových tokov, v ktorom možno
kombinovať vstupy, úpravy udalostí a výstupy. Jednou z možností
získavania údajov z relačnej databázy je vstupný modul JDBC. Modul
vykonáva databázový dotaz a z riadkov jeho výsledku vytvára udalosti;
dotaz môže byť nakonfigurovaný na jednorazové alebo pravidelné
spúšťanie [3].

Pri opakovanom načítavaní možno podľa konfigurácie uchovávať hodnotu,
od ktorej má nasledujúci dotaz pokračovať. Samotné pravidelné
spúšťanie dotazu však neurčuje kompletnú synchronizačnú sémantiku:
spôsob zachytenia zmien, spracovanie odstránených údajov, poradie
udalostí a nadväznosť na zápis do cieľového úložiska sú osobitnými
vlastnosťami konkrétneho dátového toku [3] [7].

## 5 Vyrovnávacia pamäť a dátové štruktúry

### 5.1 Princíp vyrovnávacej pamäte

Vyrovnávacia pamäť (*cache*) uchováva údaje alebo výsledky operácií
tak, aby ich bolo možné opätovne použiť bez vykonania celej pôvodnej
cesty k zdroju. Pri požiadavke na hodnotu môže nastať **cache hit**,
keď sa požadovaná položka nachádza v cache, alebo **cache miss**,
keď sa v nej nenachádza. Pri miss sa podľa zvolenej stratégie môže
hodnota načítať zo zdrojového úložiska a následne uložiť do cache [8].

Cache môže byť súkromná pre jednu inštanciu aplikácie alebo zdieľaná
medzi viacerými procesmi. Pri lokálnej cache má každá inštancia
vlastnú kópiu údajov; pri zdieľanej cache k tej istej vrstve
pristupuje viacero inštancií. Rozdiel sa týka umiestnenia údajov,
komunikácie aj spôsobu, akým sa zmeny prejavujú jednotlivým
používateľom [9].

Údaj uložený v cache je odvodený od iného zdroja alebo výpočtu
a môže predstavovať jeho skorší stav. Nájdenie položky v cache
preto samo osebe nedokazuje, že obsahuje najnovšiu hodnotu. Spôsob
určenia životnosti položky a spracovania zmien je súčasťou významu
cache, nie vlastnosťou, ktorú by zabezpečoval už samotný prístup
pomocou kľúča [8] [9].

### 5.2 Stratégie načítania a zápisu

Pri vzore **cache-aside** aplikácia najprv skontroluje cache. Ak
položku nenájde, načíta ju zo zdrojového úložiska a môže ju do cache
vložiť. Pri zmene zdrojových údajov sa súvisiaca položka môže
invalidovať, aby sa pri ďalšom čítaní znovu načítala zo zdroja.
Aplikácia pritom riadi spoluprácu medzi oboma vrstvami [8].

Pri prístupe *read-through* môže načítanie chýbajúcej hodnoty
zabezpečovať samotná cache vrstva. Pri *write-through* sa v rámci
logického zápisu pracuje aj s cache, aj so zdrojovým úložiskom;
konkrétne poradie a záruky závisia od implementácie. Pri
*write-behind* sa zmena najprv prijíma vo vrstve cache a do zdroja sa
prenáša neskôr. Oneskorený zápis vyžaduje osobitne uvažovať o strate
alebo opakovanom spracovaní dosiaľ neprenesených zmien [8] [9] [12].

Kapacita cache býva obmedzená, preto systém môže položky odstraňovať
podľa času platnosti (*time to live*, TTL) alebo podľa pravidla
uvoľňovania miesta. Príkladom pravidla je LRU (*least recently
used*), ktoré pracuje s informáciou o nedávnom použití položiek.
Expirácia a uvoľnenie miesta určujú dostupnosť položky v cache;
nie sú samy osebe zárukou okamžitého zachytenia každej zmeny
zdrojového údaja [9].

### 5.3 Cache výsledkov a vyhľadávací index

Cache výsledkov môže ukladať odpoveď pre konkrétnu kombináciu
vyhľadávacích parametrov. Kľúč takejto položky musí zodpovedať tomu,
čo určuje obsah odpovede: okrem samotného textu to môžu byť filtre,
spôsob kombinovania podmienok, radenie alebo stránka výsledkov.
Ak sú výsledky obmedzené oprávneniami používateľa, súčasťou významu
odpovede je aj príslušný bezpečnostný kontext.

Odlišný prístup predstavuje odvodené úložisko so samostatnými
vyhľadávacími indexmi nad údajmi. Namiesto uloženia odpovede na jeden
konkrétny dotaz uchováva vyhľadávaciu reprezentáciu záznamov,
z ktorej možno zostaviť odpovede na rôzne dotazy. Takéto úložisko
môže byť umiestnené v pamäti a spolupracovať s cache rozhraním, ale
nie je automaticky totožné s cache-aside ukladajúcou výsledky
jednotlivých požiadaviek [6] [8].

Neprítomnosť položky v cache sa líši od uloženej odpovede, ktorej
výsledkom je prázdna množina. Ak systém ukladá aj prázdne výsledky,
hovoríme o negatívnom cachovaní; takáto položka môže po zmene zdroja
prestať zodpovedať aktuálnemu stavu. Podobne ani prázdny výsledok
odvodeného indexu sám osebe neodhaľuje, či je množina zdrojových
údajov skutočne prázdna alebo index ešte neobsahuje všetky zmeny.

### 5.4 Dátové štruktúry pre prístup k údajom

Hashovacia tabuľka organizuje položky pomocou hashovacej funkcie,
ktorá mapuje kľúč na pozíciu alebo oblasť úložiska. Rôzne kľúče
môžu viesť k rovnakej hodnote, preto je potrebné riešiť kolízie.
Pri vhodných predpokladoch o rozložení kľúčov a zaplnení tabuľky
je očakávaný čas základného prístupu konštantný; najhorší prípad
a nároky na pamäť závisia od použitej implementácie. Hashovacia
tabuľka je prirodzene založená na hľadaní podľa kľúča, nie na
usporiadaní hodnôt [17, kap. 5].

Usporiadané stromové štruktúry zachovávajú vzťah medzi kľúčmi.
To umožňuje pracovať s hodnotami podľa ich poradia alebo vyhľadávať
rozsahy. Prefixový strom (*trie*) organizuje cesty podľa častí kľúča
a môže sprístupniť položky so spoločným prefixom. Čas potrebný na
vytvorenie úplného výstupu závisí okrem nájdenia prefixu aj od
počtu zodpovedajúcich položiek [17, kap. 6, 13–14].

Pri viacerých vyhľadávacích atribútoch možno indexy chápať ako
zobrazenia z hodnôt na množiny identifikátorov záznamov. Zoznamy
identifikátorov sa potom dajú kombinovať podľa logiky požiadavky.
Prístup podľa identifikátora, index textových termínov a usporiadaný
index pre rozsahy sú rozdielne štruktúry; ich použitie a potrebné
informácie sa viažu na typ príslušnej operácie [6] [17].

### 5.5 Aktualizácia a súbežnosť

Pri viacerých čitateľoch a zapisovateľoch môže nastať súbeh medzi
načítaním a zmenou položky. Napríklad jedno čítanie získa starú
hodnotu zo zdroja, zatiaľ čo iná operácia hodnotu zmení a invaliduje
cache; ak prvé čítanie následne uloží svoj starší výsledok do cache,
vznikne opätovne zastaraná položka. Takýto stav súvisí s poradím
udalostí, nie iba s prítomnosťou invalidácie [18, s. 388].

Prístup k súbežne meneným štruktúram možno organizovať pomocou
uzamykania, nemenných snímok alebo verziovania. Pri viacerých
indexoch nad tým istým záznamom je dôležitý aj vzťah medzi ich
aktualizáciami: čítanie môže inak pozorovať kombináciu starého
a nového stavu. Konkrétne záruky sú vlastnosťou zvolenej
implementácie a jej synchronizačných pravidiel.

## 6 Konzistencia, synchronizácia a škálovateľnosť

### 6.1 Zdrojové a odvodené údaje

Zdrojové úložisko môže predstavovať autoritatívny stav údajov, zatiaľ
čo cache alebo vyhľadávací index uchováva odvodenú kópiu na
sprístupnenie vybraných operácií. Po zmene v zdroji musí byť zmena
prenesená a spracovaná aj v odvodenej reprezentácii, ak má obsahovať
nový stav. Medzi potvrdením zmeny v zdroji a jej dostupnosťou
v ďalšej vrstve preto môže existovať časový odstup [7] [27].

Pri **eventuálnej konzistencii** môžu čitatelia dočasne pozorovať
odlišné verzie údaja. Ak neprichádzajú ďalšie zmeny a predchádzajúce
zmeny sa úspešne doručia a spracujú, kópie napokon dosiahnu rovnaký
stav. Tento model sám osebe neurčuje konkrétnu maximálnu dobu oneskorenia
ani nezaručuje, že každé čítanie bezprostredne uvidí posledný zápis.
Vlastnosť *read-your-writes* predstavuje osobitnú požiadavku, aby
klient po vlastnom zápise videl jeho následok pri ďalšom čítaní [27].

Ak sa vyhľadávanie vykonáva nad viacerými kópiami alebo vrstvami,
možno pozorovať aj čiastočnú zastaranosť: niektoré výsledky už
zodpovedajú novému stavu, iné ešte nie. Presmerovanie na zdroj pri
úplne prázdnom výsledku rieši iba určitú situáciu; z neprázdnej
odpovede samotnej nemožno určiť, či obsahuje všetky aktuálne
zodpovedajúce záznamy.

### 6.2 Sledovanie a prenos zmien

Jednou z možností synchronizácie je načítanie úplnej množiny údajov
a následné spracovanie zmien. Pri tomto prístupe je potrebné definovať
vzťah medzi stavom počiatočného načítania a bodom, od ktorého sa
zmeny čítajú. Ak sa údaje menia aj počas vytvárania počiatočnej
kópie, poradie a hranica jednotlivých krokov ovplyvňujú, ktoré zmeny
sa dostanú do odvodenej reprezentácie [7] [16].

SQL Server poskytuje mechanizmus **Change Tracking** na zisťovanie
zmenených riadkov sledovaných tabuliek. Sprístupňuje identifikáciu
zmeneného riadku, typ operácie a ďalšie informácie o zmene. Aktuálne
hodnoty možno pri existujúcich riadkoch získať zo zdrojovej tabuľky;
Change Tracking neslúži ako úplná história všetkých medzihodnôt
jednotlivých zmien [7].

Funkcia `CHANGETABLE(CHANGES ...)` používa poslednú synchronizačnú
verziu na získanie zmien po tejto verzii. Informácie o zmenách sa
uchovávajú podľa nastavenej retenčnej doby, a preto je potrebné
posudzovať platnosť uloženej verzie. Ak požadované zmeny už nie sú
dostupné, pokračovanie iba od zastaranej verzie nemusí poskytnúť
úplnú nadväznosť na zdrojový stav [16].

Pri opakovanom prenose sa môže tá istá zmena doručiť viackrát alebo
sa zmeny môžu spracovať v inom poradí. **Idempotentná** operácia má
pri opakovaní rovnaký výsledný účinok ako pri jednom vykonaní.
Identifikátor záznamu, verzia a spracovanie odstránenia sú príkladmi
informácií, ktoré môžu byť súčasťou pravidiel aktualizácie odvodenej
kópie. Uchovávanie poslednej načítanej hodnoty v dátovom toku samo
osebe nevyjadruje všetky záruky o jej použití v cieľovom úložisku [3].

### 6.3 Rozdelenie údajov a replikácia

Vertikálne škálovanie označuje zmenu dostupných zdrojov jednej
inštancie, napríklad výpočtovej kapacity alebo pamäte. Horizontálne
škálovanie pracuje s viacerými inštanciami, medzi ktoré možno rozdeliť
údaje alebo požiadavky. Pri rozdelení údajov (*partitioning*,
*sharding*) je potrebné určiť pravidlo, podľa ktorého sa záznam
priradí k príslušnej časti úložiska [22].

Dotaz zacielený na jednu časť úložiska sa spracúva inak než dotaz,
ktorý musí zohľadniť viacero častí a zlúčiť ich čiastkové odpovede.
Pravidlo rozdelenia preto súvisí aj s tým, či systém vie z podmienok
dotazu určiť príslušné umiestnenie údajov. Rozdelenie záznamov
a spracovanie výsledkov pritom predstavujú oddelené úlohy.

Replikácia vytvára ďalšie kópie údajov. V OpenSearch je replika
kópiou primárnej časti indexu a môže sa podieľať na sprístupňovaní
vyhľadávania. Rozdelenie a replikácia nie sú synonymá: rozdelenie
určuje umiestnenie častí množiny údajov, zatiaľ čo replika
predstavuje ďalšiu kópiu určitej časti. Spôsob aktualizácie replík
a poskytované záruky konzistencie závisia od konkrétneho systému [22] [27].

### 6.4 Ochrana klientskych údajov

Meno, kontaktné údaje alebo identifikátor klienta môžu predstavovať
osobné údaje, ak sa vzťahujú na identifikovanú alebo identifikovateľnú
fyzickú osobu. Za spracúvanie sa považuje aj ich uchovávanie,
organizovanie a používanie. Východiskami ochrany sú okrem iného
obmedzenie údajov na potrebný účel a primerané zabezpečenie
spracúvania [4].

Ak sa údaje nachádzajú v databáze, cache aj vyhľadávacom indexe,
ich kópie podliehajú príslušným pravidlám prístupu a životnosti
v každej z týchto vrstiev. Prístupové oprávnenia možno vyjadriť
prostredníctvom používateľov a rolí; OpenSearch umožňuje definovať
oprávnenia okrem iného na úrovni indexov, dokumentov a polí.
Ochrana sa vzťahuje aj na prenášané údaje, zálohy a záznamy
o činnosti systému [4] [20].

## Zoznam použitej literatúry

[1] CODD, E. F. A Relational Model of Data for Large Shared Data Banks.
*Communications of the ACM*. 1970, roč. 13, č. 6, s. 377–387.
DOI: [10.1145/362384.362685](https://doi.org/10.1145/362384.362685).
Abstrakt dostupný z:
<https://research.ibm.com/publications/a-relational-model-of-data-for-large-shared-data-banks>.
[cit. 2026-12-03].

[2] DEDEK, Radomír. *Porovnání a implementace plnotextového vyhledávání
v PostgreSQL a Elasticsearch do iQ Frameworku*. Diplomová práca. Brno:
Masarykova univerzita, Fakulta informatiky, 2025. Dostupné aj z:
<https://is.muni.cz/th/wfs6o/Diplomova_prace.pdf>.

[3] ELASTIC. *Jdbc input plugin*. Online. 2026. Dostupné z:
<https://www.elastic.co/docs/reference/logstash/plugins/plugins-inputs-jdbc>.
[cit. 2026-12-03].

[4] EURÓPSKY VÝBOR PRE OCHRANU ÚDAJOV. *Data protection basics*.
Online. [bez dátumu]. Dostupné z:
<https://www.edpb.europa.eu/sme/learn-the-basics/data-protection-basics_en>.
[cit. 2026-12-03].

[5] FOTOPOULOS, George, Paris KOLOVEAS, Paraskevi RAFTOPOULOU
a Christos TRYFONOPOULOS. Comparing Data Store Performance for Full-Text
Search: To SQL or to NoSQL? In: *Proceedings of the 12th International
Conference on Data Science, Technology and Applications – DATA*.
SciTePress, 2023, s. 406–413. ISBN 978-989-758-664-4.
DOI: [10.5220/0012089200003541](https://doi.org/10.5220/0012089200003541).
Plný text dostupný z:
<https://www.scitepress.org/publishedPapers/2023/120892/pdf/index.html>.
[cit. 2026-12-03].

[6] MANNING, Christopher D., Prabhakar RAGHAVAN a Hinrich SCHÜTZE.
*Introduction to Information Retrieval*. Cambridge: Cambridge
University Press, 2008. ISBN 978-0-521-86571-5. Informácie o publikácii
dostupné z:
<https://www.cis.uni-muenchen.de/publications/introduction-to-information-retrieval.html>.
[cit. 2026-12-03].

[7] MICROSOFT. *About Change Tracking*. Online. 2025. Dostupné z:
<https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/about-change-tracking-sql-server?view=sql-server-ver17>.
[cit. 2026-12-03].

[8] MICROSOFT. *Cache-Aside Pattern*. Online. 2025. Dostupné z:
<https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside>.
[cit. 2026-12-03].

[9] MICROSOFT. *Caching Guidance*. Online. 2026. Dostupné z:
<https://learn.microsoft.com/en-us/azure/architecture/best-practices/caching>.
[cit. 2026-12-03].

[10] MICROSOFT. *Collation and Unicode Support*. Online. 2026. Dostupné z:
<https://learn.microsoft.com/en-us/sql/relational-databases/collations/collation-and-unicode-support?view=sql-server-ver17>.
[cit. 2026-12-03].

[11] MICROSOFT. *Full-Text Search*. Online. 2026. Dostupné z:
<https://learn.microsoft.com/en-us/sql/relational-databases/search/full-text-search?view=sql-server-ver17>.
[cit. 2026-12-03].

[12] MICROSOFT. *Improve performance by using a cache*. Online. 2026.
Dostupné z:
<https://learn.microsoft.com/en-us/azure/azure-sql/database/how-to-cache?view=azuresql>.
[cit. 2026-12-03].

[13] MICROSOFT. *Index Architecture and Design Guide*. Online. 2026.
Dostupné z:
<https://learn.microsoft.com/en-us/sql/relational-databases/sql-server-index-design-guide?view=sql-server-ver17>.
[cit. 2026-12-03].

[14] MICROSOFT. *Query Processing Architecture Guide*. Online. 2026.
Dostupné z:
<https://learn.microsoft.com/en-us/sql/relational-databases/query-processing-architecture-guide?view=sql-server-ver17>.
[cit. 2026-12-03].

[15] MICROSOFT. *Transaction Locking and Row Versioning Guide*. Online.
2026. Dostupné z:
<https://learn.microsoft.com/en-us/sql/relational-databases/sql-server-transaction-locking-and-row-versioning-guide?view=sql-server-ver17>.
[cit. 2026-12-03].

[16] MICROSOFT. *Work with Change Tracking*. Online. 2025. Dostupné z:
<https://learn.microsoft.com/en-us/sql/relational-databases/track-changes/work-with-change-tracking-sql-server?view=sql-server-ver17>.
[cit. 2026-12-03].

[17] MORIN, Pat. *Open Data Structures (in Java)*. Vydanie 0.1G. Online.
[bez dátumu]. Dostupné z: <https://opendatastructures.org/ods-java.pdf>.
[cit. 2026-12-03].

[18] NISHTALA, Rajesh a kol. Scaling Memcache at Facebook. In: *10th
USENIX Symposium on Networked Systems Design and Implementation
(NSDI 13)*. USENIX Association, 2013, s. 385–398.
ISBN 978-1-931971-00-3. Dostupné z:
<https://www.usenix.org/conference/nsdi13/technical-sessions/presentation/nishtala>.
[cit. 2026-12-03].

[19] OPENSEARCH PROJECT. *Boolean query*. Online. [bez dátumu].
Dostupné z: <https://docs.opensearch.org/latest/query-dsl/compound/bool/>.
[cit. 2026-12-03].

[20] OPENSEARCH PROJECT. *Defining users and roles*. Online. [bez dátumu].
Dostupné z:
<https://docs.opensearch.org/latest/security/access-control/users-roles/>.
[cit. 2026-12-03].

[21] OPENSEARCH PROJECT. *Keyword field type*. Online. [bez dátumu].
Dostupné z:
<https://docs.opensearch.org/latest/mappings/supported-field-types/keyword/>.
[cit. 2026-12-03].

[22] OPENSEARCH PROJECT. *OpenSearch concepts*. Online. [bez dátumu].
Dostupné z: <https://docs.opensearch.org/latest/getting-started/concepts/>.
[cit. 2026-12-03].

[23] OPENSEARCH PROJECT. *Query and filter context*. Online.
[bez dátumu]. Dostupné z:
<https://docs.opensearch.org/latest/query-dsl/query-filter-context/>.
[cit. 2026-12-03].

[24] OPENSEARCH PROJECT. *Refresh Index API*. Online. [bez dátumu].
Dostupné z:
<https://docs.opensearch.org/latest/api-reference/index-apis/refresh/>.
[cit. 2026-12-03].

[25] OPENSEARCH PROJECT. *Text analysis*. Online. [bez dátumu].
Dostupné z: <https://docs.opensearch.org/latest/analyzers/>.
[cit. 2026-12-03].

[26] OPENSEARCH PROJECT. *Update Document API*. Online. [bez dátumu].
Dostupné z:
<https://docs.opensearch.org/latest/api-reference/document-apis/update-document/>.
[cit. 2026-12-03].

[27] VOGELS, Werner. *Eventually Consistent – Revisited*. Online. 2008.
Dostupné z:
<https://www.allthingsdistributed.com/2008/12/eventually_consistent.html>.
[cit. 2026-12-03].
