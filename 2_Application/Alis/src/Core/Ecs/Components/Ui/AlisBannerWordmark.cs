// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:AlisBannerWordmark.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using Alis.Core.Graphic;

namespace Alis.Core.Ecs.Components.Ui
{
    /// <summary>
    ///     Embedded white anti-aliased "Alis" wordmark drawn by <see cref="AlisBanner" />.
    ///     Pixels store only the alpha mask so the splash can tint the letters with any foreground color.
    /// </summary>
    internal static class AlisBannerWordmark
    {
        /// <summary>Wordmark mask width in pixels.</summary>
        internal const int Width = 320;

        /// <summary>Wordmark mask height in pixels.</summary>
        internal const int Height = 140;

        /// <summary>Base64-packed 4-bit alpha mask for the 320x140 wordmark.</summary>
        private const string PackedAlpha =
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAASIiIiIiIiIiIiIiIiIiIQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACIiIiIiIiIiIiIiIiIAAAAAAAAAAAAAAiIiIi" +
            "IiIiIiIiIiIhAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAn///////////////////kAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB////////////" +
            "/////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "Ae///////////////////9AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8g" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAX/////" +
            "///////////////1AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAJ////////////" +
            "////////+gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADf//////////////////" +
            "//8QAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAC//////////////////////YAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACf/////////////////////9AAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAC///////////////////////1AAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAB///////////////////////+wAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA3///////////////////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABP////////////////////////cAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAv////////////////////////+AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAP//////" +
            "//////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA//////////////////////////0AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////" +
            "////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAj/////////////////////////+AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAA" +
            "AAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAO//////////////////////////wAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAA" +
            "AAAAH/////////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAP///////////////////////////EAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB//" +
            "///////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAI///////////////////////////4AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////" +
            "////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "Df///////////////////////////hAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH///////////////" +
            "//IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAC//////" +
            "//////////////////////9QAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACP////////////" +
            "////////////////sAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA3///////////////////" +
            "//////////IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABv//////////////////////////" +
            "///5AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAAZmZmZmZmZmZmZmZmZhAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA3//////////////////////////////xAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA///////////////////////////////9gAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAn///////////////////////////////wAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAe////////////////////////////////IAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAA/////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAX////////////////////////////////1AAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAP////////////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAM////////////////////////////////+gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD///" +
            "//////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAP/////////////////////////////////4AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA//////////" +
            "///////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAH//////////////////////////////////UAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAP////////////////" +
            "8gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAC//////////////////////////////////7AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAA7//////////////////////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAABv////////////////+/////////////////+AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "3////////////////+P/////////////////4QAAAAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAATV6q8ze/+3MupdTAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABP//////" +
            "//////////+Q7/////////////////YAAAAAAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAli9///////////////+ynUQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAr/////////////" +
            "////QJ/////////////////8AAAAAAAAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAAzMzMzMzMzMzMzMzMzAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAASt//////////////////////+3IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAe/////////////////gBP" +
            "/////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAA" +
            "AAAAAAAAADnv//////////////////////////xxAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAf/////////////////cADP//////" +
            "//////////+QAAAAAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAAAAAA" +
            "Ao3//////////////////////////////pUQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAO/////////////////xAAb/////////////" +
            "////8QAAAAAAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAAAAA7//////" +
            "////////////////////////////5wAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAX/////////////////oAAB//////////////////cA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAAAAAZ//////////////" +
            "//////////////////////+xAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAL/////////////////1AAAL/////////////////8AAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAAABv/////////////////////" +
            "/////////////////kAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAH/////////////////4AAABv/////////////////yAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAAPv////////////////////////////" +
            "///////////5AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAG/////////////////4AAAAHv////////////////9wAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAAGP////////////////////////////////////" +
            "/////8MAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACv////////////////8QAAAAj/////////////////sAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAd///////////////////////////////////////////+" +
            "IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA7////////////////7AAAAAD//////////////////EAAAAAAAAAAAAAAAAAAAAAAAAAAP//////" +
            "//////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAj////////////////////////////////////////////9EAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAABP////////////////9gAAAAAN/////////////////2AAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////" +
            "////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAA//////////////////////////////////////////////8EAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAr/////////////////EAAAAACv////////////////+wAAAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAA" +
            "AAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAB3//////////////////////////////////////////////6AAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAv////////////////+wAAAAAAb/////////////////8wAAAAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAA" +
            "AAAAH/////////////////IAAAAAAAAAAAAAG////////////////////////////////////////////////4AAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAn/////////////////YAAAAAAB//////////////////oAAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB//" +
            "///////////////yAAAAAAAAAAAAAK/////////////////////////////////////////////////1AAAAAAAAAAAAAAAAAAAAAAAAAAAAAe" +
            "/////////////////zAAAAAAAM//////////////////EAAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////" +
            "////////8gAAAAAAAAAAAAL/////////////////////////////////////////////////+gAAAAAAAAAAAAAAAAAAAAAAAAAAAAb///////" +
            "//////////4AAAAAAAB//////////////////3AAAAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH///////////////" +
            "//IAAAAAAAAAAAAK///////////////////////+3N7///////////////////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAL//////////////" +
            "///4AAAAAAAAL//////////////////AAAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAA" +
            "AAAAAAAAH////////////////////YUhAAAAAlfP////////////////////oAAAAAAAAAAAAAAAAAAAAAAAAAAAL/////////////////8wAA" +
            "AAAAAAv/////////////////8wAAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAA" +
            "AF///////////////////FAAAAAAAAAAAn3///////////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAJ/////////////////7AAAAAAAAAF" +
            "//////////////////oAAAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAACf////" +
            "/////////////EAAAAAAAAAAAAAAOf/////////////////5AAAAAAAAAAAAAAAAAAAAAAAAAAH/////////////////9QAAAAAAAAAN//////" +
            "////////////EAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAA3///////////" +
            "/////8AAAAAAAAAAAAAAAABe/////////////////xAAAAAAAAAAAAAAAAAAAAAAAAAH/////////////////+AAAAAAAAAACP////////////" +
            "/////1AAAAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAf////////////////9Q" +
            "AAAAAAAAAAAAAAAAA/////////////////9gAAAAAAAAAAAAAAAAAAAAAAAADP////////////////+QAAAAAAAAAAP/////////////////+Q" +
            "AAAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAP////////////////9AAAAAAAA" +
            "AAAAAAAAAABv////////////////oAAAAAAAAAAAAAAAAAAAAAAAAC//////////////////QAAAAAAAAAAA3/////////////////wAAAAAAA" +
            "AAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAG////////////////+QAAAAAAAAAAAAAA" +
            "AAAAC////////////////9AAAAAAAAAAAAAAAAAAAAAAAAB//////////////////AAAAAAAAAAAAH//////////////////MAAAAAAAAAAAAA" +
            "AAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAACf////////////////YAAAAAAAAAAAAAAAAAAAP/" +
            "///////////////zAAAAAAAAAAAAAAAAAAAAAAAAz/////////////////UAAAAAAAAAAAAf/////////////////6AAAAAAAAAAAAAAAAAAAA" +
            "AAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAv////////////////0AAAAAAAAAAAAAAAAAAAAr///////" +
            "////////9gAAAAAAAAAAAAAAAAAAAAAAAf/////////////////xAAAAAAAAAAAADP/////////////////xAAAAAAAAAAAAAAAAAAAAAAD///" +
            "//////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAM////////////////9gAAAAAAAAAAAAAAAAAAAG//////////////" +
            "//gAAAAAAAAAAAAAAAAAAAAAAAb/////////////////wAAAAAAAAAAAAAj/////////////////9gAAAAAAAAAAAAAAAAAAAAAA//////////" +
            "///////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAADf////////////////kAAAAAAAAAAAAAAAAAAAA////////////////6AAAA" +
            "AAAAAAAAAAAAAAAAAAAM/////////////////4AAAAAAAAAAAAAF//////////////////wAAAAAAAAAAAAAAAAAAAAAAP////////////////" +
            "8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAA3////////////////+AAAAAAAAAAAAAAAAAAAAH////////////////AAAAAAAAAAA" +
            "AAAAAAAAAAAAT/////////////////9AAAAAAAAAAAAAAe//////////////////QAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAA" +
            "AAAAAAAB/////////////////yAAAAAAAAAAAO/////////////////3AAAAAAAAAAAAAAAAAAAAiIiIiIiIiIiIiIiIcAAAAAAAAAAAAAAAAA" +
            "AAAAAL/////////////////+AAAAAAAAAAAAAACf/////////////////7AAAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAA" +
            "Af////////////////8gAAAAAAAAAADf/////////////////0AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAL/" +
            "////////////////+AAAAAAAAAAAAAAAT//////////////////yAAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////" +
            "////////////IAAAAAAAAAAA3//////////////////3AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAH////////" +
            "//////////MAAAAAAAAAAAAAAA7/////////////////9wAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB////////////" +
            "/////yAAAAAAAAAAAM///////////////////8MAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADf//////////////" +
            "///QAAAAAAAAAAAAAAAJ//////////////////0AAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8g" +
            "AAAAAAAAAACv////////////////////gQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAF//////////////////YAAA" +
            "AAAAAAAAAAAAA///////////////////MAAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAA" +
            "AAAAb/////////////////////+4UQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADP/////////////////gAAAAAAAAAA" +
            "AAAAAAC//////////////////4AAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAD//" +
            "//////////////////////+2MAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAC//////////////////kAAAAAAAAAAAAAAAAA" +
            "b//////////////////AAAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAO////////" +
            "//////////////////6mIAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABv/////////////////0AAAAAAAAAAAAAAAAAB//////" +
            "////////////8QAAAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAACv//////////////" +
            "//////////////6mIAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAr/////////////////0AAAAAAAAAAAAAAAAAAL////////////" +
            "//////YAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAb/////////////////////" +
            "//////////63MAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAe/////////////////3AAAAAAAAAAAAAAAAAABP/////////////////9" +
            "AAAAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAB7///////////////////////////" +
            "//////7KdSAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAb/////////////////8QAAAAAAAAAAAAAAAAAADf/////////////////1AAAAAA" +
            "AAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAF//////////////////////////////////" +
            "///9lRAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAM/////////////////8AAAAAAAAAAAAAAAAAAAAr/////////////////+wAAAAAAAAAAAA" +
            "AAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAK///////////////////////////////////////p" +
            "QAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAL/////////////////+AAAAAAAAAAAAAAAAAAAAH//////////////////8gAAAAAAAAAAAAAAAAAA" +
            "/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAd////////////////////////////////////////6TAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAI//////////////////QAAAAAAAAAAAAAAAAAAAA///////////////////cAAAAAAAAAAAAAAAAAAP//////" +
            "//////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAu/////////////////////////////////////////6IAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAHv/////////////////hAAAAAAAAAAAAAAAAAAAADf/////////////////9EAAAAAAAAAAAAAAAAAD/////////////" +
            "////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAt//////////////////////////////////////////yCAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAH//////////////////yIiIiIiIiIiIiIiIiIiIiIz//////////////////2AAAAAAAAAAAAAAAAAA/////////////////yAA" +
            "AAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAt///////////////////////////////////////////3AAAAAAAAAAAAAAAAAAAA" +
            "AAAADf///////////////////////////////////////////////////////////AAAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAA" +
            "AAAAH/////////////////IAAAAAAAAAAAAAAAAb///////////////////////////////////////////7IAAAAAAAAAAAAAAAAAAAAAAD//" +
            "//////////////////////////////////////////////////////////8gAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB//" +
            "///////////////yAAAAAAAAAAAAAAAAAH7///////////////////////////////////////////cAAAAAAAAAAAAAAAAAAAAACf////////" +
            "////////////////////////////////////////////////////UAAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////" +
            "////////8gAAAAAAAAAAAAAAAAABv///////////////////////////////////////////oAAAAAAAAAAAAAAAAAAAAA7///////////////" +
            "/////////////////////////////////////////////5AAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH///////////////" +
            "//IAAAAAAAAAAAAAAAAAAAbv//////////////////////////////////////////gAAAAAAAAAAAAAAAAAAABf//////////////////////" +
            "///////////////////////////////////////gAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAA" +
            "AAAAAAAAAAAAAAAAFI3/////////////////////////////////////////gAAAAAAAAAAAAAAAAAAAn/////////////////////////////" +
            "////////////////////////////////9QAAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAA" +
            "AAAAAAAAAAAAWv////////////////////////////////////////kAAAAAAAAAAAAAAAAAAN////////////////////////////////////" +
            "//////////////////////////sAAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAA" +
            "AAAAAAAVr///////////////////////////////////////YAAAAAAAAAAAAAAAAAP///////////////////////////////////////////" +
            "////////////////////IAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAFa3////////////////////////////////////+IAAAAAAAAAAAAAAAAJ//////////////////////////////////////////////////" +
            "/////////////3AAAAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAAJ7" +
            "///////////////////////////////////6AAAAAAAAAAAAAAAAHv////////////////////////////////////////////////////////" +
            "///////RAAAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAJXrO//" +
            "/////////////////////////////0AAAAAAAAAAAAAAAI////////////////////////////////////////////////////////////////" +
            "9gAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADfP//////" +
            "//////////////////////+QAAAAAAAAAAAAAADf////////////////////////////////////////////////////////////////wAAAAA" +
            "AAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAVnf//////////" +
            "////////////////0AAAAAAAAAAAAAAE//////////////////////////////////////////////////////////////////IAAAAAAAAAAA" +
            "AAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABIz///////////////" +
            "//////////IAAAAAAAAAAAAACv/////////////////////////////////////////////////////////////////4AAAAAAAAAAAAAAD///" +
            "//////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAKO////////////////////" +
            "///3AAAAAAAAAAAAAC///////////////////////////////////////////////////////////////////hAAAAAAAAAAAAAA//////////" +
            "///////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADau////////////////////+gAA" +
            "AAAAAAAAAACf//////////////////////////////////////////////////////////////////9QAAAAAAAAAAAAAP////////////////" +
            "8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAZ////////////////////4AAAAAAAAA" +
            "AAAA7///////////////////////////////////////////////////////////////////gAAAAAAAAAAAAAD/////////////////IAAAAA" +
            "AAAAAAAB/////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADz///////////////////EAAAAAAAAAAAA///" +
            "/////////////////////////////////////////////////////////////////8AAAAAAAAAAAAAA/////////////////yAAAAAAAAAAAA" +
            "Af////////////////8gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAn//////////////////yAAAAAAAAAAAAf/////////" +
            "///////////////////////////////////////////////////////////xAAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////" +
            "////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAn/////////////////8wAAAAAAAAAAAM////////////////" +
            "////////////////////////////////////////////////////+AAAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB////////////" +
            "/////yAAAAAAAAADmZmZmZmZmZmZmZmZQAAAAAAAAAAAAAAAAAAAAAAAz/////////////////MAAAAAAAAAAAP///////////////////////" +
            "//////////////////////////////////////////////4QAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8g" +
            "AAAAAAAABP///////////////4AAAAAAAAAAAAAAAAAAAAAAAF/////////////////zAAAAAAAAAAAI//////////////////ozMzMzMzMzMz" +
            "MzMzMzMzMzMzMzMzMzMzOf//////////////////YAAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAA" +
            "AAL///////////////+QAAAAAAAAAAAAAAAAAAAAAAAv////////////////8gAAAAAAAAAADv/////////////////0AAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAP//////////////////7AAAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAB////" +
            "////////////wAAAAAAAAAAAAAAAAAAAAAAAD/////////////////IAAAAAAAAAAF//////////////////4AAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAA7//////////////////yAAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAP//////////" +
            "/////+AAAAAAAAAAAAAAAAAAAAAAAA/////////////////xAAAAAAAAAADP/////////////////6AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AJ//////////////////+QAAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAADP///////////////1" +
            "AAAAAAAAAAAAAAAAAAAAAAAP////////////////4AAAAAAAAAAE//////////////////9gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABf////" +
            "//////////////8QAAAAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAn////////////////QAAAAAA" +
            "AAAAAAAAAAAAAAAAL////////////////8AAAAAAAAAACf//////////////////IAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAL///////////" +
            "////////cAAAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAG////////////////9gAAAAAAAAAAAA" +
            "AAAAAAAAAF////////////////+QAAAAAAAAAB7//////////////////QAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA3/////////////////" +
            "/8AAAAAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAv////////////////4gAAAAAAAAAAAAAAAAAA" +
            "AACf////////////////YAAAAAAAAABv//////////////////gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAI///////////////////yAAAA" +
            "AAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAADv////////////////wAAAAAAAAAAAAAAAAAAAAA7///" +
            "/////////////0AAAAAAAAAAz//////////////////yAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAv//////////////////9gAAAAAAAAAA" +
            "/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAn/////////////////kAAAAAAAAAAAAAAAAAAACf//////////" +
            "//////4AAAAAAAAAAv//////////////////sAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAC///////////////////oAAAAAAAAAAP//////" +
            "//////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAD//////////////////kAAAAAAAAAAAAAAAAAAa/////////////////7" +
            "AAAAAAAAAAf//////////////////0AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAX///////////////////EAAAAAAAAAD/////////////" +
            "////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAL//////////////////wwAAAAAAAAAAAAAAAE7/////////////////9wAAAAAA" +
            "AAAL//////////////////4AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA7//////////////////2AAAAAAAAAA/////////////////yAA" +
            "AAAAAAAAAAAf////////////////8gAAAAAAAAAABf//////////////////+RAAAAAAAAAAAAABn///////////////////MAAAAAAAAADv//" +
            "///////////////4AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAJ//////////////////+wAAAAAAAAAP////////////////8gAAAAAAAA" +
            "AAAAH/////////////////IAAAAAAAAAAADf///////////////////oEAAAAAAAAAAAbf///////////////////AAAAAAAAAAF//////////" +
            "////////8wAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABP//////////////////8gAAAAAAAAD/////////////////IAAAAAAAAAAAAB//" +
            "///////////////yAAAAAAAAAAAAj/////////////////////t0EAAAAAAmrv////////////////////UAAAAAAAAADP////////////////" +
            "/8AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADf//////////////////kAAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////" +
            "////////8gAAAAAAAAAAAC7///////////////////////3Lurve//////////////////////+gAAAAAAAAAE//////////////////9QAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAf///////////////////EAAAAAAAAP////////////////8gAAAAAAAAAAAAH///////////////" +
            "//IAAAAAAAAAAAAE///////////////////////////////////////////////////9EAAAAAAAAACv/////////////////+EAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAC///////////////////2AAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAA" +
            "AAAAAAAAAI//////////////////////////////////////////////////9AAAAAAAAAAB//////////////////+wAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAL///////////////////AAAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAA" +
            "AAAM/////////////////////////////////////////////////4AAAAAAAAAABv//////////////////gAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAABv//////////////////8wAAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAd//" +
            "//////////////////////////////////////////////wAAAAAAAAAAA3//////////////////zAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAHv//////////////////oAAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAc////////" +
            "///////////////////////////////////////jAAAAAAAAAABv//////////////////0AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAv///////////////////IAAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAu//////////////" +
            "///////////////////////////////9IAAAAAAAAAAAv//////////////////4AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAH////" +
            "///////////////3AAAAAAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAt////////////////////" +
            "////////////////////////wgAAAAAAAAAAAf//////////////////8wAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABP//////////" +
            "/////////QAAAAAAD/////////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAAAb//////////////////////////" +
            "////////////////+xAAAAAAAAAAAAX//////////////////9AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAH/////////////////" +
            "//8gAAAAAA/////////////////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAAAH////////////////////////////////" +
            "/////////6AAAAAAAAAAAAAK//////////////////9gAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAr///////////////////cAAA" +
            "AAAP////////////////8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAAAEz/////////////////////////////////////" +
            "/9YAAAAAAAAAAAAADv/////////////////+AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAD///////////////////8AAAAAAD///" +
            "//////////////IAAAAAAAAAAAAB/////////////////yAAAAAAAAAAAAAAAAAAAAPP///////////////////////////////////9UAAAAA" +
            "AAAAAAAAAF//////////////////+QAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAN///////////////////xAAAAAA//////////" +
            "///////yAAAAAAAAAAAAAf////////////////8gAAAAAAAAAAAAAAAAAAAABd//////////////////////////////////gAAAAAAAAAAAAA" +
            "AAC///////////////////QAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACP//////////////////9gAAAAAP////////////////" +
            "8gAAAAAAAAAAAAH/////////////////IAAAAAAAAAAAAAAAAAAAAAAX3//////////////////////////////+kgAAAAAAAAAAAAAAAB////" +
            "///////////////QAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAP///////////////////wAAAAAD/////////////////IAAAAA" +
            "AAAAAAAB/////////////////yAAAAAAAAAAAAAAAAAAAAAAAASe///////////////////////////8YQAAAAAAAAAAAAAAAAAVVVVVVVVVVV" +
            "VVVVVVVVMAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAVVVVVVVVVVVVVVVVVVVVAAAAAAVVVVVVVVVVVVVVVVVRAAAAAAAAAAAA" +
            "AFVVVVVVVVVVVVVVVVUQAAAAAAAAAAAAAAAAAAAAAAAAAUab7////////////////////9qFIAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAFXrO/////////////bljEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACNFeIiYiIdlMgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

        /// <summary>Lazily created image shared across frames and splash sessions.</summary>
        private static readonly Lazy<Image> CachedImage = new Lazy<Image>(CreateImage);

        /// <summary>Gets the cached image with white RGB channels and the embedded alpha mask.</summary>
        internal static Image Texture => CachedImage.Value;

        /// <summary>Decodes the packed mask into a white RGBA image.</summary>
        /// <returns>The decoded image.</returns>
        private static Image CreateImage()
        {
            byte[] packed = Convert.FromBase64String(PackedAlpha);
            byte[] pixels = new byte[Width * Height * 4];
            for (int i = 0; i < Width * Height; i++)
            {
                int packedByte = packed[i >> 1];
                int nibble = (i & 1) == 0 ? packedByte >> 4 : packedByte & 0x0F;
                int offset = i * 4;
                pixels[offset] = 255;
                pixels[offset + 1] = 255;
                pixels[offset + 2] = 255;
                pixels[offset + 3] = (byte) (nibble * 17);
            }

            return Image.FromRgba(Width, Height, pixels);
        }
    }
}