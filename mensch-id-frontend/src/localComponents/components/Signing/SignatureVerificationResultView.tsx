import { Alert, Table } from 'react-bootstrap';
import { resolveText } from '../../../sharedCommonComponents/helpers/Globalizer';
import { formatDateTime } from '../../helpers/Formatter';
import { buildSigningKeyUrl, resolveSignatureVerificationStatus, resolveSigningKeyStatus } from '../../helpers/SignatureRequestHelpers';
import { SignatureVerificationStatus, SigningKeyStatus } from '../../types/enums';
import { Models } from '../../types/models';

interface SignatureVerificationResultViewProps {
    result: Models.Signing.SignatureVerificationResult;
}

export const SignatureVerificationResultView = (props: SignatureVerificationResultViewProps) => {

    const { result } = props;
    const isValid = result.status === SignatureVerificationStatus.Valid;

    return (
        <div className='my-3'>
            <Alert variant={isValid ? 'success' : 'danger'}>
                <strong>{resolveSignatureVerificationStatus(result.status)}</strong>
            </Alert>
            {result.keyStatus === SigningKeyStatus.Compromised
            ? <Alert variant='warning'>{resolveText("VerifySignature_KeyCompromised")}</Alert>
            : null}
            <Table borderless size='sm'>
                <tbody>
                    {result.menschId
                    ? <tr>
                        <th>웃ID</th>
                        <td>{result.menschId}</td>
                    </tr>
                    : null}
                    {result.signedAt
                    ? <tr>
                        <th>{resolveText("VerifySignature_SignedAt")}</th>
                        <td>{formatDateTime(new Date(result.signedAt))}</td>
                    </tr>
                    : null}
                    {result.submitterName
                    ? <tr>
                        <th>{resolveText("SignatureRequest_Submitter")}</th>
                        <td>{result.submitterName}</td>
                    </tr>
                    : null}
                    {result.description
                    ? <tr>
                        <th>{resolveText("SignatureRequest_Description")}</th>
                        <td style={{ whiteSpace: 'pre-wrap' }}>{result.description}</td>
                    </tr>
                    : null}
                    {result.filename
                    ? <tr>
                        <th>{resolveText("SignatureRequest_Filename")}</th>
                        <td>{result.filename}</td>
                    </tr>
                    : null}
                    {result.mimeType
                    ? <tr>
                        <th>{resolveText("SignatureRequest_MimeType")}</th>
                        <td>{result.mimeType}</td>
                    </tr>
                    : null}
                    <tr>
                        <th>{resolveText("VerifySignature_FileSha512")}</th>
                        <td><code className='text-break'>{result.sha512}</code></td>
                    </tr>
                    {result.keyId
                    ? <tr>
                        <th>{resolveText("VerifySignature_Key")}</th>
                        <td>
                            <a href={buildSigningKeyUrl(result.keyId)} target='_blank' rel='noreferrer'>{result.keyId}</a>
                            {result.keyStatus ? <span className='ms-2'>({resolveSigningKeyStatus(result.keyStatus)})</span> : null}
                        </td>
                    </tr>
                    : null}
                </tbody>
            </Table>
        </div>
    );

};
