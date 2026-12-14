import { Nav, NavDropdown } from 'react-bootstrap';
import { useNavigate } from 'react-router-dom';
import { resolveText } from '../../../sharedCommonComponents/helpers/Globalizer';

interface ToolsMenuProps {}

export const ToolsMenu = (props: ToolsMenuProps) => {

    const navigate = useNavigate();

    return (
        <Nav>
            <NavDropdown title={resolveText("Menu_Tools")}>
                <NavDropdown.Item onClick={() => navigate("/challenge")}>{resolveText("SendChallenge")}</NavDropdown.Item>
                <NavDropdown.Item onClick={() => navigate("/request-signature")}>{resolveText("Menu_RequestSignature")}</NavDropdown.Item>
                <NavDropdown.Item onClick={() => navigate("/verify-signature")}>{resolveText("Menu_VerifySignature")}</NavDropdown.Item>
            </NavDropdown>
        </Nav>
    );

};
