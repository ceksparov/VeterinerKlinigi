// Randevu alma / düzenleme sayfasındaki "Boş saatler" kutusu.
//
// Hizmet ve tarih seçilince REST API'ye istek atılır:
//     GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
// Dönen JSON'daki her hekim için boş saatler buton olarak listelenir.
// Bir saate tıklanınca formdaki Hekim ve Saat kutuları doldurulur.
// Bu sadece kolaylıktır: kullanıcı saati elle de yazabilir, son kontrolü her zaman sunucu yapar.
$(function () {
    const $hizmet = $("#HizmetId");
    const $tarih = $("#Tarih");
    const $veteriner = $("#VeterinerId");
    const $saat = $("#Saat");
    const $kutu = $("#bos-saatler");

    function bosSaatleriGetir() {
        const hizmetId = $hizmet.val();
        const tarih = $tarih.val();

        if (!hizmetId || !tarih) {
            $kutu.html('<p class="soluk mb-0">Boş saatleri görmek için hizmet ve tarih seçin.</p>');
            return;
        }

        $kutu.html('<p class="soluk mb-0">Yükleniyor…</p>');

        $.getJSON("/api/veterinerler/uygun", { hizmetId: hizmetId, tarih: tarih })
            .done(function (hekimler) {
                if (hekimler.length === 0) {
                    $kutu.html('<p class="soluk mb-0">Bu tarihte bu hizmet için boş saat yok. Başka bir gün deneyin.</p>');
                    return;
                }

                $kutu.empty();
                hekimler.forEach(function (h) {
                    const $grup = $("<div class='mb-3'></div>");
                    $grup.append($("<div></div>").text(h.veteriner));

                    const $liste = $("<div class='saat-listesi'></div>");
                    h.saatler.forEach(function (saat) {
                        $("<button type='button' class='btn btn-outline-secondary btn-sm'></button>")
                            .text(saat)
                            .on("click", function () {
                                $veteriner.val(h.veterinerId).trigger("change");
                                $saat.val(saat).trigger("change");
                                $kutu.find("button").removeClass("secili");
                                $(this).addClass("secili");
                            })
                            .appendTo($liste);
                    });

                    $grup.append($liste);
                    $kutu.append($grup);
                });
            })
            .fail(function () {
                $kutu.html('<p class="soluk mb-0">Boş saatler alınamadı.</p>');
            });
    }

    $hizmet.on("change", bosSaatleriGetir);
    $tarih.on("change", bosSaatleriGetir);
    bosSaatleriGetir();
});
