import { resolveText } from '../../sharedCommonComponents/helpers/Globalizer';

export const ContactPage = () => {

    return (
        <>
            <h1>{resolveText("Impressum")}</h1>

            <h2>{resolveText("Impressum_AccordingToLaw")}</h2>
            <p>
                shEHRd gGmbH i.Gr.<br />
                Poststr. 28<br />
                69115 Heidelberg<br />
                Germany<br/>
                {resolveText("Impressum_CEO")}: Jan Scholtyßek (웃ID: 19891117-XMWT3)
            </p>

            <h2>{resolveText("Contact")}</h2>
            <p>
                {resolveText("Telephone")}: <a href='tel:+49 174 6322405'>+49 174 6322405</a><br />
                {resolveText("Email")}: <a href='mailto:info@shehrd.eu'>info@shehrd.eu</a>
            </p>
            
            <p>
                <small>{resolveText("Source")}: <a href="https://www.e-recht24.de/impressum-generator.html">https://www.e-recht24.de/impressum-generator.html</a></small>
            </p>
        </>
    );

}
export default ContactPage;