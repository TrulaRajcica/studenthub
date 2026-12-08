// Odabir i obrezivanje profilne slike u pregledniku (TIM4-71).
// Korisnik odabere sliku, pomakne je i poveca unutar kvadrata, a na slanje se u obrazac
// stavlja SAMO izrezani kvadrat (256x256 PNG). Poslužitelj svejedno ponovno provjerava
// format, velicinu i sadrzaj (ProfilnaSlikaServis), ovo je samo ugodnije za korisnika.
(function () {
    'use strict';

    var obrazac = document.getElementById('obrazac-slike');
    if (!obrazac) return;

    var ulaz = document.getElementById('slika-datoteka');
    var kutija = document.getElementById('rezanje');
    var platno = document.getElementById('rezanje-platno');
    var zoom = document.getElementById('rezanje-zoom');
    var greska = document.getElementById('slika-greska');
    var gumb = document.getElementById('slika-spremi');
    var ctx = platno.getContext('2d');

    var VELICINA = platno.width;                 // izlaz je kvadrat VELICINA x VELICINA
    var DOZVOLJENI = ['image/png', 'image/jpeg'];
    var NAJVISE_IZVORNA = 10 * 1024 * 1024;      // izvornik prije obrezivanja; izrezana slika je puno manja

    var slika = null;                            // ucitana slika (Image)
    var osnovno = 1;                             // faktor kod kojeg manja stranica tocno popuni kvadrat
    var zadnjaSkala = 1;
    var pomak = { x: 0, y: 0 };                  // gdje je gornji lijevi kut slike unutar kvadrata
    var povlaci = false;
    var zadnjaTocka = { x: 0, y: 0 };

    function skala() {
        return osnovno * parseFloat(zoom.value);
    }

    // Slika uvijek mora potpuno prekrivati kvadrat, da u izrezu nema praznih rubova.
    function ogranici() {
        var s = skala();
        pomak.x = Math.min(0, Math.max(VELICINA - slika.width * s, pomak.x));
        pomak.y = Math.min(0, Math.max(VELICINA - slika.height * s, pomak.y));
    }

    function crtaj() {
        var s = skala();
        ctx.fillStyle = '#ffffff';
        ctx.fillRect(0, 0, VELICINA, VELICINA);
        ctx.drawImage(slika, pomak.x, pomak.y, slika.width * s, slika.height * s);
    }

    function prikaziGresku(poruka) {
        greska.textContent = poruka;
    }

    function ponisti() {
        slika = null;
        gumb.disabled = true;
        kutija.classList.add('d-none');
    }

    ulaz.addEventListener('change', function () {
        prikaziGresku('');
        ponisti();

        var datoteka = ulaz.files[0];
        if (!datoteka) return;

        if (DOZVOLJENI.indexOf(datoteka.type) === -1) {
            prikaziGresku('Slika mora biti PNG ili JPG.');
            ulaz.value = '';
            return;
        }
        if (datoteka.size > NAJVISE_IZVORNA) {
            prikaziGresku('Slika je prevelika (najviše 10 MB).');
            ulaz.value = '';
            return;
        }

        var url = URL.createObjectURL(datoteka);
        var img = new Image();
        img.onload = function () {
            URL.revokeObjectURL(url);
            slika = img;
            osnovno = VELICINA / Math.min(img.width, img.height);
            zoom.value = 1;
            zadnjaSkala = osnovno;
            // pocetni izrez: sredina slike
            pomak.x = (VELICINA - img.width * osnovno) / 2;
            pomak.y = (VELICINA - img.height * osnovno) / 2;
            kutija.classList.remove('d-none');
            gumb.disabled = false;
            crtaj();
        };
        img.onerror = function () {
            URL.revokeObjectURL(url);
            prikaziGresku('Datoteku nije moguće otvoriti kao sliku.');
            ulaz.value = '';
        };
        img.src = url;
    });

    // Povecanje drzi istu tocku slike u sredini kvadrata.
    zoom.addEventListener('input', function () {
        if (!slika) return;
        var nova = skala();
        var sredinaX = (VELICINA / 2 - pomak.x) / zadnjaSkala;
        var sredinaY = (VELICINA / 2 - pomak.y) / zadnjaSkala;
        pomak.x = VELICINA / 2 - sredinaX * nova;
        pomak.y = VELICINA / 2 - sredinaY * nova;
        zadnjaSkala = nova;
        ogranici();
        crtaj();
    });

    platno.addEventListener('pointerdown', function (e) {
        if (!slika) return;
        povlaci = true;
        zadnjaTocka = { x: e.clientX, y: e.clientY };
        platno.setPointerCapture(e.pointerId);
        platno.style.cursor = 'grabbing';
    });

    platno.addEventListener('pointermove', function (e) {
        if (!povlaci || !slika) return;
        // platno se u CSS-u moze smanjiti, pa pomak preracunavamo u piksele platna
        var omjer = VELICINA / platno.getBoundingClientRect().width;
        pomak.x += (e.clientX - zadnjaTocka.x) * omjer;
        pomak.y += (e.clientY - zadnjaTocka.y) * omjer;
        zadnjaTocka = { x: e.clientX, y: e.clientY };
        ogranici();
        crtaj();
    });

    function prestani() {
        povlaci = false;
        platno.style.cursor = 'grab';
    }
    platno.addEventListener('pointerup', prestani);
    platno.addEventListener('pointercancel', prestani);

    obrazac.addEventListener('submit', function (e) {
        e.preventDefault();
        if (!slika) {
            prikaziGresku('Odaberi sliku.');
            return;
        }

        gumb.disabled = true;
        platno.toBlob(function (blob) {
            if (!blob) {
                gumb.disabled = false;
                prikaziGresku('Izrezivanje nije uspjelo. Pokušaj ponovno.');
                return;
            }
            // u polje za datoteku stavljamo izrezanu sliku umjesto originala
            var prijenos = new DataTransfer();
            prijenos.items.add(new File([blob], 'profil.png', { type: 'image/png' }));
            ulaz.files = prijenos.files;
            obrazac.submit();   // submit() ne okida ovaj handler ponovno
        }, 'image/png');
    });
})();
