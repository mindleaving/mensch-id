import { Table } from 'react-bootstrap';
import { CopyButton } from '../../../sharedCommonComponents/components/CopyButton';
import { resolveText } from '../../../sharedCommonComponents/helpers/Globalizer';
import { formatDateTime } from '../../helpers/Formatter';
import { formatDataSize } from '../../helpers/SignatureRequestHelpers';
import { ViewModels } from '../../types/viewModels';

interface SignatureRequestDetailsProps {
    request: ViewModels.SignatureRequestViewModel;
}

export const SignatureRequestDetails = (props: SignatureRequestDetailsProps) => {

    const { request } = props;

    return (
        <Table borderless size='sm'>
            <tbody>
                <tr>
                    <th>{resolveText("SignatureRequest_Submitter")}</th>
                    <td>{request.submitterName ?? <i>{resolveText("SignatureRequest_AnonymousSubmitter")}</i>}</td>
                </tr>
                <tr>
                    <th>{resolveText("SignatureRequest_Description")}</th>
                    <td style={{ whiteSpace: 'pre-wrap' }}>{request.description}</td>
                </tr>
                {request.filename
                ? <tr>
                    <th>{resolveText("SignatureRequest_Filename")}</th>
                    <td>{request.filename}</td>
                </tr>
                : null}
                {request.mimeType
                ? <tr>
                    <th>{resolveText("SignatureRequest_MimeType")}</th>
                    <td>{request.mimeType}</td>
                </tr>
                : null}
                <tr>
                    <th>{resolveText("SignatureRequest_DataSize")}</th>
                    <td>{formatDataSize(request.dataSize)}</td>
                </tr>
                <tr>
                    <th>SHA512</th>
                    <td>
                        <code className='text-break'>{request.sha512}</code>
                        <CopyButton value={request.sha512} size="xs" className='ms-2' />
                    </td>
                </tr>
                <tr>
                    <th>{resolveText("SignatureRequest_ExpiresAt")}</th>
                    <td>{formatDateTime(new Date(request.expiresAt))}</td>
                </tr>
            </tbody>
        </Table>
    );

};
