// Form sayfalarında, jQuery Validation dosyalarından SONRA yüklenir (_ValidationScriptsPartial).
// İstemci tarafı doğrulamada ondalık sayı düzeltmesi.
// jQuery Validation sayıları "120.50" (nokta) bekler; Türkçe'de ise "120,50" (virgül) yazılır.
// Sunucu tr-TR kültüründe virgülü doğru okuyor; tarayıcıdaki kontrol de virgülü kabul etsin diye
// "number" ve "range" kurallarını virgülü noktaya çevirerek kontrol edecek şekilde değiştiriyoruz.
if (window.jQuery && jQuery.validator) {
    const sayiyaCevir = deger => parseFloat(String(deger).replace(/\./g, "").replace(",", "."));

    jQuery.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?\d+(?:[.,]\d+)?$/.test(value.replace(/\./g, ""));
    };

    jQuery.validator.methods.range = function (value, element, param) {
        const sayi = sayiyaCevir(value);
        return this.optional(element) || (sayi >= param[0] && sayi <= param[1]);
    };
}
