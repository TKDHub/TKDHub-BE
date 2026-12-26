export interface Country { iso: string; name: string; dial: string; }

const RAW = `JO|Jordan|962;PS|Palestine|970;SA|Saudi Arabia|966;AE|United Arab Emirates|971;KW|Kuwait|965;QA|Qatar|974;BH|Bahrain|973;OM|Oman|968;YE|Yemen|967;IQ|Iraq|964;SY|Syria|963;LB|Lebanon|961;EG|Egypt|20;LY|Libya|218;TN|Tunisia|216;DZ|Algeria|213;MA|Morocco|212;SD|Sudan|249;SS|South Sudan|211;MR|Mauritania|222;SO|Somalia|252;DJ|Djibouti|253;KM|Comoros|269;TR|Türkiye|90;IR|Iran|98;IL|Israel|972;CY|Cyprus|357;US|United States|1;CA|Canada|1;GB|United Kingdom|44;IE|Ireland|353;FR|France|33;DE|Germany|49;IT|Italy|39;ES|Spain|34;PT|Portugal|351;NL|Netherlands|31;BE|Belgium|32;LU|Luxembourg|352;CH|Switzerland|41;AT|Austria|43;SE|Sweden|46;NO|Norway|47;DK|Denmark|45;FI|Finland|358;IS|Iceland|354;PL|Poland|48;CZ|Czechia|420;SK|Slovakia|421;HU|Hungary|36;RO|Romania|40;BG|Bulgaria|359;GR|Greece|30;HR|Croatia|385;SI|Slovenia|386;RS|Serbia|381;BA|Bosnia and Herzegovina|387;ME|Montenegro|382;MK|North Macedonia|389;AL|Albania|355;XK|Kosovo|383;MD|Moldova|373;UA|Ukraine|380;BY|Belarus|375;RU|Russia|7;KZ|Kazakhstan|7;UZ|Uzbekistan|998;TM|Turkmenistan|993;KG|Kyrgyzstan|996;TJ|Tajikistan|992;AZ|Azerbaijan|994;AM|Armenia|374;GE|Georgia|995;LT|Lithuania|370;LV|Latvia|371;EE|Estonia|372;MT|Malta|356;LI|Liechtenstein|423;MC|Monaco|377;AD|Andorra|376;SM|San Marino|378;IN|India|91;PK|Pakistan|92;BD|Bangladesh|880;LK|Sri Lanka|94;NP|Nepal|977;BT|Bhutan|975;MV|Maldives|960;AF|Afghanistan|93;CN|China|86;HK|Hong Kong|852;MO|Macau|853;TW|Taiwan|886;JP|Japan|81;KR|South Korea|82;KP|North Korea|850;MN|Mongolia|976;VN|Vietnam|84;TH|Thailand|66;MY|Malaysia|60;SG|Singapore|65;ID|Indonesia|62;PH|Philippines|63;MM|Myanmar|95;KH|Cambodia|855;LA|Laos|856;BN|Brunei|673;TL|Timor-Leste|670;AU|Australia|61;NZ|New Zealand|64;FJ|Fiji|679;PG|Papua New Guinea|675;WS|Samoa|685;TO|Tonga|676;MX|Mexico|52;GT|Guatemala|502;BZ|Belize|501;SV|El Salvador|503;HN|Honduras|504;NI|Nicaragua|505;CR|Costa Rica|506;PA|Panama|507;CU|Cuba|53;DO|Dominican Republic|1809;JM|Jamaica|1876;HT|Haiti|509;PR|Puerto Rico|1787;TT|Trinidad and Tobago|1868;BS|Bahamas|1242;BB|Barbados|1246;CO|Colombia|57;VE|Venezuela|58;EC|Ecuador|593;PE|Peru|51;BO|Bolivia|591;CL|Chile|56;AR|Argentina|54;UY|Uruguay|598;PY|Paraguay|595;BR|Brazil|55;GY|Guyana|592;SR|Suriname|597;ZA|South Africa|27;NG|Nigeria|234;GH|Ghana|233;KE|Kenya|254;ET|Ethiopia|251;TZ|Tanzania|255;UG|Uganda|256;RW|Rwanda|250;BI|Burundi|257;CD|DR Congo|243;CG|Congo|242;CM|Cameroon|237;CI|Côte d’Ivoire|225;SN|Senegal|221;ML|Mali|223;BF|Burkina Faso|226;NE|Niger|227;TD|Chad|235;GN|Guinea|224;SL|Sierra Leone|232;LR|Liberia|231;TG|Togo|228;BJ|Benin|229;GM|Gambia|220;GA|Gabon|241;AO|Angola|244;MZ|Mozambique|258;ZM|Zambia|260;ZW|Zimbabwe|263;MW|Malawi|265;BW|Botswana|267;NA|Namibia|264;MG|Madagascar|261;MU|Mauritius|230;SC|Seychelles|248;ER|Eritrea|291;LS|Lesotho|266;SZ|Eswatini|268`;

export const COUNTRIES: Country[] = RAW.split(';').map(r => { const [iso, name, dial] = r.split('|'); return { iso, name, dial: '+' + dial }; });
export const DEFAULT_ISO = 'JO';

/** Splits a stored phone number (like +962791234567) into a country and the national digits. */
export function splitPhone(value: string, fallbackIso = DEFAULT_ISO): { iso: string; national: string } {
  const v = (value ?? '').trim();
  if (!v.startsWith('+')) return { iso: fallbackIso, national: v.replace(/[^\d]/g, '') };
  const digits = v.slice(1).replace(/[^\d]/g, '');
  // Longest dial code wins (so +1876 is Jamaica, not the US); ties go to the first listed.
  let best: Country | null = null;
  for (const c of COUNTRIES) {
    const d = c.dial.slice(1);
    if (digits.startsWith(d) && (!best || d.length > best.dial.length - 1)) best = c;
  }
  const keep = best && COUNTRIES.find(c => c.iso === fallbackIso && c.dial === best!.dial);
  const pick = keep ?? best ?? COUNTRIES.find(c => c.iso === fallbackIso)!;
  return { iso: pick.iso, national: digits.slice(pick.dial.length - 1) };
}

export function joinPhone(iso: string, national: string): string {
  const n = (national ?? '').replace(/[^\d]/g, '').replace(/^0+/, '');
  if (!n) return '';
  return (COUNTRIES.find(c => c.iso === iso)?.dial ?? '') + n;
}
