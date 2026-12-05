/*
 *  Copyright 2026 Chosen Few Software
 *  This file is part of QuadrupleLib.
 *
 *  QuadrupleLib is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU Lesser General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 *
 *  QuadrupleLib is distributed in the hope that it will be useful,
 *  but WITHOUT ANY WARRANTY; without even the implied warranty of
 *  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *  GNU Lesser General Public License for more details.
 *
 *  You should have received a copy of the GNU Lesser General Public License
 *  along with QuadrupleLib.  If not, see <https://www.gnu.org/licenses/>.
 */

// Fixed-size little-endian limb containers for the wide-integer routines in
// WideInt.cs. Each struct is a regular sequence of L000..LNNN fields plus a ref
// indexer; there is no code generator, so if a width ever changes, add or remove
// trailing fields by hand and update the caller-supplied width arguments at every
// call site (WideInt takes widths as parameters; there is no shared constant to
// keep in sync).
// The flat field layout plus the bounds-checked ref indexer is the shape
// verified to compile under ILGPUC v2.0 (Metal) by the build spike — a one-off,
// not CI-gated; like the other ILGPU claims in BREAKING_CHANGES §7, it is
// expected, not guaranteed.

namespace QuadrupleLib.Utilities
{

    /// <summary>
    /// The 11-word little-endian 704-bit slice of 2/π for a given exponent, supplied by
    /// <c>IAccelerator&lt;T&gt;.GetTwoOverPiSlice</c> to the on-the-fly reduction. Word <c>i</c>
    /// holds bit range [64i, 64(i+1)); <c>L000</c> is the least-significant word. See
    /// <c>TwoOverPiGenerator</c> for how the slice is derived. The eleven public fields are a
    /// permanent public-API commitment (the struct is the return type of the interface member);
    /// they cannot later be made internal without a breaking change.
    /// </summary>
unsafe public struct TwoOverPiSlice
{
    public ulong L000;   // least-significant word (bits [0, 64))
    public ulong L001;
    public ulong L002;
    public ulong L003;
    public ulong L004;
    public ulong L005;
    public ulong L006;
    public ulong L007;
    public ulong L008;
    public ulong L009;
    public ulong L010;

    /// <summary>
    /// Limb <paramref name="i"/> (little-endian). Deliberately <c>internal</c>: the struct is
    /// public because <c>IAccelerator&lt;T&gt;.GetTwoOverPiSlice</c> returns it, but the
    /// <c>p + i</c> pointer form must not be a public write primitive — external code uses the
    /// fields. The index is bounds-checked (throws <see cref="IndexOutOfRangeException"/>
    /// outside the 11 limbs) so a mistyped width fails loudly instead of silently addressing
    /// adjacent memory; the check is uniform per loop iteration, so it introduces no warp
    /// divergence in a SIMT kernel (a perfectly predictable branch; the residual cost is
    /// unmeasured, as with the other ILGPU claims in BREAKING_CHANGES §7). Keeping the
    /// indexer internal preserves the ILGPU-verified shape (flat fields + ref indexer) for
    /// in-assembly use while removing the public memory-corruption surface.
    /// </summary>
    internal ref ulong this[int i]
    {
        get
        {
            if ((uint)i >= 11)
                throw new IndexOutOfRangeException();
            fixed (ulong* p = &L000)
            {
                return ref *(p + i);
            }
        }
    }
}

unsafe internal struct Wide21
{
    public ulong L000;
    public ulong L001;
    public ulong L002;
    public ulong L003;
    public ulong L004;
    public ulong L005;
    public ulong L006;
    public ulong L007;
    public ulong L008;
    public ulong L009;
    public ulong L010;
    public ulong L011;
    public ulong L012;
    public ulong L013;
    public ulong L014;
    public ulong L015;
    public ulong L016;
    public ulong L017;
    public ulong L018;
    public ulong L019;
    public ulong L020;

    /// <summary>Limb <paramref name="i"/> (little-endian); throws <see cref="IndexOutOfRangeException"/> outside the 21 limbs.</summary>
    public ref ulong this[int i]
    {
        get
        {
            if ((uint)i >= 21)
                throw new IndexOutOfRangeException();
            fixed (ulong* p = &L000)
            {
                return ref *(p + i);
            }
        }
    }
}

unsafe internal struct Wide33
{
    public ulong L000;
    public ulong L001;
    public ulong L002;
    public ulong L003;
    public ulong L004;
    public ulong L005;
    public ulong L006;
    public ulong L007;
    public ulong L008;
    public ulong L009;
    public ulong L010;
    public ulong L011;
    public ulong L012;
    public ulong L013;
    public ulong L014;
    public ulong L015;
    public ulong L016;
    public ulong L017;
    public ulong L018;
    public ulong L019;
    public ulong L020;
    public ulong L021;
    public ulong L022;
    public ulong L023;
    public ulong L024;
    public ulong L025;
    public ulong L026;
    public ulong L027;
    public ulong L028;
    public ulong L029;
    public ulong L030;
    public ulong L031;
    public ulong L032;

    /// <summary>Limb <paramref name="i"/> (little-endian); throws <see cref="IndexOutOfRangeException"/> outside the 33 limbs.</summary>
    public ref ulong this[int i]
    {
        get
        {
            if ((uint)i >= 33)
                throw new IndexOutOfRangeException();
            fixed (ulong* p = &L000)
            {
                return ref *(p + i);
            }
        }
    }
}

unsafe internal struct Wide272
{
    public ulong L000;
    public ulong L001;
    public ulong L002;
    public ulong L003;
    public ulong L004;
    public ulong L005;
    public ulong L006;
    public ulong L007;
    public ulong L008;
    public ulong L009;
    public ulong L010;
    public ulong L011;
    public ulong L012;
    public ulong L013;
    public ulong L014;
    public ulong L015;
    public ulong L016;
    public ulong L017;
    public ulong L018;
    public ulong L019;
    public ulong L020;
    public ulong L021;
    public ulong L022;
    public ulong L023;
    public ulong L024;
    public ulong L025;
    public ulong L026;
    public ulong L027;
    public ulong L028;
    public ulong L029;
    public ulong L030;
    public ulong L031;
    public ulong L032;
    public ulong L033;
    public ulong L034;
    public ulong L035;
    public ulong L036;
    public ulong L037;
    public ulong L038;
    public ulong L039;
    public ulong L040;
    public ulong L041;
    public ulong L042;
    public ulong L043;
    public ulong L044;
    public ulong L045;
    public ulong L046;
    public ulong L047;
    public ulong L048;
    public ulong L049;
    public ulong L050;
    public ulong L051;
    public ulong L052;
    public ulong L053;
    public ulong L054;
    public ulong L055;
    public ulong L056;
    public ulong L057;
    public ulong L058;
    public ulong L059;
    public ulong L060;
    public ulong L061;
    public ulong L062;
    public ulong L063;
    public ulong L064;
    public ulong L065;
    public ulong L066;
    public ulong L067;
    public ulong L068;
    public ulong L069;
    public ulong L070;
    public ulong L071;
    public ulong L072;
    public ulong L073;
    public ulong L074;
    public ulong L075;
    public ulong L076;
    public ulong L077;
    public ulong L078;
    public ulong L079;
    public ulong L080;
    public ulong L081;
    public ulong L082;
    public ulong L083;
    public ulong L084;
    public ulong L085;
    public ulong L086;
    public ulong L087;
    public ulong L088;
    public ulong L089;
    public ulong L090;
    public ulong L091;
    public ulong L092;
    public ulong L093;
    public ulong L094;
    public ulong L095;
    public ulong L096;
    public ulong L097;
    public ulong L098;
    public ulong L099;
    public ulong L100;
    public ulong L101;
    public ulong L102;
    public ulong L103;
    public ulong L104;
    public ulong L105;
    public ulong L106;
    public ulong L107;
    public ulong L108;
    public ulong L109;
    public ulong L110;
    public ulong L111;
    public ulong L112;
    public ulong L113;
    public ulong L114;
    public ulong L115;
    public ulong L116;
    public ulong L117;
    public ulong L118;
    public ulong L119;
    public ulong L120;
    public ulong L121;
    public ulong L122;
    public ulong L123;
    public ulong L124;
    public ulong L125;
    public ulong L126;
    public ulong L127;
    public ulong L128;
    public ulong L129;
    public ulong L130;
    public ulong L131;
    public ulong L132;
    public ulong L133;
    public ulong L134;
    public ulong L135;
    public ulong L136;
    public ulong L137;
    public ulong L138;
    public ulong L139;
    public ulong L140;
    public ulong L141;
    public ulong L142;
    public ulong L143;
    public ulong L144;
    public ulong L145;
    public ulong L146;
    public ulong L147;
    public ulong L148;
    public ulong L149;
    public ulong L150;
    public ulong L151;
    public ulong L152;
    public ulong L153;
    public ulong L154;
    public ulong L155;
    public ulong L156;
    public ulong L157;
    public ulong L158;
    public ulong L159;
    public ulong L160;
    public ulong L161;
    public ulong L162;
    public ulong L163;
    public ulong L164;
    public ulong L165;
    public ulong L166;
    public ulong L167;
    public ulong L168;
    public ulong L169;
    public ulong L170;
    public ulong L171;
    public ulong L172;
    public ulong L173;
    public ulong L174;
    public ulong L175;
    public ulong L176;
    public ulong L177;
    public ulong L178;
    public ulong L179;
    public ulong L180;
    public ulong L181;
    public ulong L182;
    public ulong L183;
    public ulong L184;
    public ulong L185;
    public ulong L186;
    public ulong L187;
    public ulong L188;
    public ulong L189;
    public ulong L190;
    public ulong L191;
    public ulong L192;
    public ulong L193;
    public ulong L194;
    public ulong L195;
    public ulong L196;
    public ulong L197;
    public ulong L198;
    public ulong L199;
    public ulong L200;
    public ulong L201;
    public ulong L202;
    public ulong L203;
    public ulong L204;
    public ulong L205;
    public ulong L206;
    public ulong L207;
    public ulong L208;
    public ulong L209;
    public ulong L210;
    public ulong L211;
    public ulong L212;
    public ulong L213;
    public ulong L214;
    public ulong L215;
    public ulong L216;
    public ulong L217;
    public ulong L218;
    public ulong L219;
    public ulong L220;
    public ulong L221;
    public ulong L222;
    public ulong L223;
    public ulong L224;
    public ulong L225;
    public ulong L226;
    public ulong L227;
    public ulong L228;
    public ulong L229;
    public ulong L230;
    public ulong L231;
    public ulong L232;
    public ulong L233;
    public ulong L234;
    public ulong L235;
    public ulong L236;
    public ulong L237;
    public ulong L238;
    public ulong L239;
    public ulong L240;
    public ulong L241;
    public ulong L242;
    public ulong L243;
    public ulong L244;
    public ulong L245;
    public ulong L246;
    public ulong L247;
    public ulong L248;
    public ulong L249;
    public ulong L250;
    public ulong L251;
    public ulong L252;
    public ulong L253;
    public ulong L254;
    public ulong L255;
    public ulong L256;
    public ulong L257;
    public ulong L258;
    public ulong L259;
    public ulong L260;
    public ulong L261;
    public ulong L262;
    public ulong L263;
    public ulong L264;
    public ulong L265;
    public ulong L266;
    public ulong L267;
    public ulong L268;
    public ulong L269;
    public ulong L270;
    public ulong L271;

    /// <summary>Limb <paramref name="i"/> (little-endian); throws <see cref="IndexOutOfRangeException"/> outside the 272 limbs.</summary>
    public ref ulong this[int i]
    {
        get
        {
            if ((uint)i >= 272)
                throw new IndexOutOfRangeException();
            fixed (ulong* p = &L000)
            {
                return ref *(p + i);
            }
        }
    }
}

unsafe internal struct Wide544
{
    public ulong L000;
    public ulong L001;
    public ulong L002;
    public ulong L003;
    public ulong L004;
    public ulong L005;
    public ulong L006;
    public ulong L007;
    public ulong L008;
    public ulong L009;
    public ulong L010;
    public ulong L011;
    public ulong L012;
    public ulong L013;
    public ulong L014;
    public ulong L015;
    public ulong L016;
    public ulong L017;
    public ulong L018;
    public ulong L019;
    public ulong L020;
    public ulong L021;
    public ulong L022;
    public ulong L023;
    public ulong L024;
    public ulong L025;
    public ulong L026;
    public ulong L027;
    public ulong L028;
    public ulong L029;
    public ulong L030;
    public ulong L031;
    public ulong L032;
    public ulong L033;
    public ulong L034;
    public ulong L035;
    public ulong L036;
    public ulong L037;
    public ulong L038;
    public ulong L039;
    public ulong L040;
    public ulong L041;
    public ulong L042;
    public ulong L043;
    public ulong L044;
    public ulong L045;
    public ulong L046;
    public ulong L047;
    public ulong L048;
    public ulong L049;
    public ulong L050;
    public ulong L051;
    public ulong L052;
    public ulong L053;
    public ulong L054;
    public ulong L055;
    public ulong L056;
    public ulong L057;
    public ulong L058;
    public ulong L059;
    public ulong L060;
    public ulong L061;
    public ulong L062;
    public ulong L063;
    public ulong L064;
    public ulong L065;
    public ulong L066;
    public ulong L067;
    public ulong L068;
    public ulong L069;
    public ulong L070;
    public ulong L071;
    public ulong L072;
    public ulong L073;
    public ulong L074;
    public ulong L075;
    public ulong L076;
    public ulong L077;
    public ulong L078;
    public ulong L079;
    public ulong L080;
    public ulong L081;
    public ulong L082;
    public ulong L083;
    public ulong L084;
    public ulong L085;
    public ulong L086;
    public ulong L087;
    public ulong L088;
    public ulong L089;
    public ulong L090;
    public ulong L091;
    public ulong L092;
    public ulong L093;
    public ulong L094;
    public ulong L095;
    public ulong L096;
    public ulong L097;
    public ulong L098;
    public ulong L099;
    public ulong L100;
    public ulong L101;
    public ulong L102;
    public ulong L103;
    public ulong L104;
    public ulong L105;
    public ulong L106;
    public ulong L107;
    public ulong L108;
    public ulong L109;
    public ulong L110;
    public ulong L111;
    public ulong L112;
    public ulong L113;
    public ulong L114;
    public ulong L115;
    public ulong L116;
    public ulong L117;
    public ulong L118;
    public ulong L119;
    public ulong L120;
    public ulong L121;
    public ulong L122;
    public ulong L123;
    public ulong L124;
    public ulong L125;
    public ulong L126;
    public ulong L127;
    public ulong L128;
    public ulong L129;
    public ulong L130;
    public ulong L131;
    public ulong L132;
    public ulong L133;
    public ulong L134;
    public ulong L135;
    public ulong L136;
    public ulong L137;
    public ulong L138;
    public ulong L139;
    public ulong L140;
    public ulong L141;
    public ulong L142;
    public ulong L143;
    public ulong L144;
    public ulong L145;
    public ulong L146;
    public ulong L147;
    public ulong L148;
    public ulong L149;
    public ulong L150;
    public ulong L151;
    public ulong L152;
    public ulong L153;
    public ulong L154;
    public ulong L155;
    public ulong L156;
    public ulong L157;
    public ulong L158;
    public ulong L159;
    public ulong L160;
    public ulong L161;
    public ulong L162;
    public ulong L163;
    public ulong L164;
    public ulong L165;
    public ulong L166;
    public ulong L167;
    public ulong L168;
    public ulong L169;
    public ulong L170;
    public ulong L171;
    public ulong L172;
    public ulong L173;
    public ulong L174;
    public ulong L175;
    public ulong L176;
    public ulong L177;
    public ulong L178;
    public ulong L179;
    public ulong L180;
    public ulong L181;
    public ulong L182;
    public ulong L183;
    public ulong L184;
    public ulong L185;
    public ulong L186;
    public ulong L187;
    public ulong L188;
    public ulong L189;
    public ulong L190;
    public ulong L191;
    public ulong L192;
    public ulong L193;
    public ulong L194;
    public ulong L195;
    public ulong L196;
    public ulong L197;
    public ulong L198;
    public ulong L199;
    public ulong L200;
    public ulong L201;
    public ulong L202;
    public ulong L203;
    public ulong L204;
    public ulong L205;
    public ulong L206;
    public ulong L207;
    public ulong L208;
    public ulong L209;
    public ulong L210;
    public ulong L211;
    public ulong L212;
    public ulong L213;
    public ulong L214;
    public ulong L215;
    public ulong L216;
    public ulong L217;
    public ulong L218;
    public ulong L219;
    public ulong L220;
    public ulong L221;
    public ulong L222;
    public ulong L223;
    public ulong L224;
    public ulong L225;
    public ulong L226;
    public ulong L227;
    public ulong L228;
    public ulong L229;
    public ulong L230;
    public ulong L231;
    public ulong L232;
    public ulong L233;
    public ulong L234;
    public ulong L235;
    public ulong L236;
    public ulong L237;
    public ulong L238;
    public ulong L239;
    public ulong L240;
    public ulong L241;
    public ulong L242;
    public ulong L243;
    public ulong L244;
    public ulong L245;
    public ulong L246;
    public ulong L247;
    public ulong L248;
    public ulong L249;
    public ulong L250;
    public ulong L251;
    public ulong L252;
    public ulong L253;
    public ulong L254;
    public ulong L255;
    public ulong L256;
    public ulong L257;
    public ulong L258;
    public ulong L259;
    public ulong L260;
    public ulong L261;
    public ulong L262;
    public ulong L263;
    public ulong L264;
    public ulong L265;
    public ulong L266;
    public ulong L267;
    public ulong L268;
    public ulong L269;
    public ulong L270;
    public ulong L271;
    public ulong L272;
    public ulong L273;
    public ulong L274;
    public ulong L275;
    public ulong L276;
    public ulong L277;
    public ulong L278;
    public ulong L279;
    public ulong L280;
    public ulong L281;
    public ulong L282;
    public ulong L283;
    public ulong L284;
    public ulong L285;
    public ulong L286;
    public ulong L287;
    public ulong L288;
    public ulong L289;
    public ulong L290;
    public ulong L291;
    public ulong L292;
    public ulong L293;
    public ulong L294;
    public ulong L295;
    public ulong L296;
    public ulong L297;
    public ulong L298;
    public ulong L299;
    public ulong L300;
    public ulong L301;
    public ulong L302;
    public ulong L303;
    public ulong L304;
    public ulong L305;
    public ulong L306;
    public ulong L307;
    public ulong L308;
    public ulong L309;
    public ulong L310;
    public ulong L311;
    public ulong L312;
    public ulong L313;
    public ulong L314;
    public ulong L315;
    public ulong L316;
    public ulong L317;
    public ulong L318;
    public ulong L319;
    public ulong L320;
    public ulong L321;
    public ulong L322;
    public ulong L323;
    public ulong L324;
    public ulong L325;
    public ulong L326;
    public ulong L327;
    public ulong L328;
    public ulong L329;
    public ulong L330;
    public ulong L331;
    public ulong L332;
    public ulong L333;
    public ulong L334;
    public ulong L335;
    public ulong L336;
    public ulong L337;
    public ulong L338;
    public ulong L339;
    public ulong L340;
    public ulong L341;
    public ulong L342;
    public ulong L343;
    public ulong L344;
    public ulong L345;
    public ulong L346;
    public ulong L347;
    public ulong L348;
    public ulong L349;
    public ulong L350;
    public ulong L351;
    public ulong L352;
    public ulong L353;
    public ulong L354;
    public ulong L355;
    public ulong L356;
    public ulong L357;
    public ulong L358;
    public ulong L359;
    public ulong L360;
    public ulong L361;
    public ulong L362;
    public ulong L363;
    public ulong L364;
    public ulong L365;
    public ulong L366;
    public ulong L367;
    public ulong L368;
    public ulong L369;
    public ulong L370;
    public ulong L371;
    public ulong L372;
    public ulong L373;
    public ulong L374;
    public ulong L375;
    public ulong L376;
    public ulong L377;
    public ulong L378;
    public ulong L379;
    public ulong L380;
    public ulong L381;
    public ulong L382;
    public ulong L383;
    public ulong L384;
    public ulong L385;
    public ulong L386;
    public ulong L387;
    public ulong L388;
    public ulong L389;
    public ulong L390;
    public ulong L391;
    public ulong L392;
    public ulong L393;
    public ulong L394;
    public ulong L395;
    public ulong L396;
    public ulong L397;
    public ulong L398;
    public ulong L399;
    public ulong L400;
    public ulong L401;
    public ulong L402;
    public ulong L403;
    public ulong L404;
    public ulong L405;
    public ulong L406;
    public ulong L407;
    public ulong L408;
    public ulong L409;
    public ulong L410;
    public ulong L411;
    public ulong L412;
    public ulong L413;
    public ulong L414;
    public ulong L415;
    public ulong L416;
    public ulong L417;
    public ulong L418;
    public ulong L419;
    public ulong L420;
    public ulong L421;
    public ulong L422;
    public ulong L423;
    public ulong L424;
    public ulong L425;
    public ulong L426;
    public ulong L427;
    public ulong L428;
    public ulong L429;
    public ulong L430;
    public ulong L431;
    public ulong L432;
    public ulong L433;
    public ulong L434;
    public ulong L435;
    public ulong L436;
    public ulong L437;
    public ulong L438;
    public ulong L439;
    public ulong L440;
    public ulong L441;
    public ulong L442;
    public ulong L443;
    public ulong L444;
    public ulong L445;
    public ulong L446;
    public ulong L447;
    public ulong L448;
    public ulong L449;
    public ulong L450;
    public ulong L451;
    public ulong L452;
    public ulong L453;
    public ulong L454;
    public ulong L455;
    public ulong L456;
    public ulong L457;
    public ulong L458;
    public ulong L459;
    public ulong L460;
    public ulong L461;
    public ulong L462;
    public ulong L463;
    public ulong L464;
    public ulong L465;
    public ulong L466;
    public ulong L467;
    public ulong L468;
    public ulong L469;
    public ulong L470;
    public ulong L471;
    public ulong L472;
    public ulong L473;
    public ulong L474;
    public ulong L475;
    public ulong L476;
    public ulong L477;
    public ulong L478;
    public ulong L479;
    public ulong L480;
    public ulong L481;
    public ulong L482;
    public ulong L483;
    public ulong L484;
    public ulong L485;
    public ulong L486;
    public ulong L487;
    public ulong L488;
    public ulong L489;
    public ulong L490;
    public ulong L491;
    public ulong L492;
    public ulong L493;
    public ulong L494;
    public ulong L495;
    public ulong L496;
    public ulong L497;
    public ulong L498;
    public ulong L499;
    public ulong L500;
    public ulong L501;
    public ulong L502;
    public ulong L503;
    public ulong L504;
    public ulong L505;
    public ulong L506;
    public ulong L507;
    public ulong L508;
    public ulong L509;
    public ulong L510;
    public ulong L511;
    public ulong L512;
    public ulong L513;
    public ulong L514;
    public ulong L515;
    public ulong L516;
    public ulong L517;
    public ulong L518;
    public ulong L519;
    public ulong L520;
    public ulong L521;
    public ulong L522;
    public ulong L523;
    public ulong L524;
    public ulong L525;
    public ulong L526;
    public ulong L527;
    public ulong L528;
    public ulong L529;
    public ulong L530;
    public ulong L531;
    public ulong L532;
    public ulong L533;
    public ulong L534;
    public ulong L535;
    public ulong L536;
    public ulong L537;
    public ulong L538;
    public ulong L539;
    public ulong L540;
    public ulong L541;
    public ulong L542;
    public ulong L543;

    /// <summary>Limb <paramref name="i"/> (little-endian); throws <see cref="IndexOutOfRangeException"/> outside the 544 limbs.</summary>
    public ref ulong this[int i]
    {
        get
        {
            if ((uint)i >= 544)
                throw new IndexOutOfRangeException();
            fixed (ulong* p = &L000)
            {
                return ref *(p + i);
            }
        }
    }
}

}
