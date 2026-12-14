import { useEffect, useMemo, useState } from 'react';
import { Alert, Image } from 'react-bootstrap';
import { AsyncButton } from '../../../sharedCommonComponents/components/AsyncButton';
import { showErrorAlert } from '../../../sharedCommonComponents/helpers/AlertHelpers';
import { resolveText } from '../../../sharedCommonComponents/helpers/Globalizer';
import { getPreviewType, loadSignatureRequestData, saveBlob } from '../../helpers/SignatureRequestHelpers';
import { SignatureDataPreviewType } from '../../types/frontendEnums';
import { ViewModels } from '../../types/viewModels';

interface SignatureDataViewerProps {
    request: ViewModels.SignatureRequestViewModel;
}

export const SignatureDataViewer = (props: SignatureDataViewerProps) => {

    const { request } = props;
    const [ objectUrl, setObjectUrl ] = useState<string>();
    const [ text, setText ] = useState<string>();
    const [ isLoading, setIsLoading ] = useState<boolean>(false);
    const [ hasLoadingFailed, setHasLoadingFailed ] = useState<boolean>(false);
    const [ isDownloading, setIsDownloading ] = useState<boolean>(false);
    const previewType = useMemo(() => request.isViewable ? getPreviewType(request.mimeType, request.filename) : undefined, [ request ]);

    useEffect(() => {
        if(!previewType) {
            return;
        }
        let isCancelled = false;
        let createdObjectUrl: string | undefined;
        const loadPreview = async () => {
            setIsLoading(true);
            try {
                const blob = await loadSignatureRequestData(request.id, false);
                if(isCancelled) {
                    return;
                }
                if(previewType === SignatureDataPreviewType.Text) {
                    setText(await blob.text());
                } else {
                    createdObjectUrl = URL.createObjectURL(blob);
                    setObjectUrl(createdObjectUrl);
                }
            } catch {
                if(!isCancelled) {
                    setHasLoadingFailed(true);
                }
            } finally {
                if(!isCancelled) {
                    setIsLoading(false);
                }
            }
        };
        loadPreview();
        return () => {
            isCancelled = true;
            if(createdObjectUrl) {
                URL.revokeObjectURL(createdObjectUrl);
            }
        };
    }, [ request.id, previewType ]);

    const download = async () => {
        setIsDownloading(true);
        try {
            const blob = await loadSignatureRequestData(request.id, true);
            saveBlob(blob, request.filename ?? 'signature-request-data');
        } catch(error: any) {
            showErrorAlert(resolveText("SignatureRequest_CouldNotLoadData"), error.message);
        } finally {
            setIsDownloading(false);
        }
    };

    let preview = null;
    switch(previewType) {
        case SignatureDataPreviewType.Pdf:
            preview = objectUrl
                ? <iframe src={objectUrl} title={request.filename ?? 'PDF'} className='w-100 border' style={{ height: '75vh' }} />
                : null;
            break;
        case SignatureDataPreviewType.Image:
            preview = objectUrl
                ? <Image src={objectUrl} alt={request.filename ?? ''} fluid className='border' />
                : null;
            break;
        case SignatureDataPreviewType.Text:
            preview = text !== undefined
                ? <pre className='border p-3 bg-body-tertiary' style={{ maxHeight: '75vh', whiteSpace: 'pre-wrap' }}>{text}</pre>
                : null;
            break;
        default:
            preview = <Alert variant='info'>{resolveText("SignatureRequest_NoPreview")}</Alert>;
            break;
    }

    return (
        <div className='my-3'>
            {isLoading ? <Alert variant='light'>{resolveText("Loading...")}</Alert> : null}
            {hasLoadingFailed ? <Alert variant='danger'>{resolveText("SignatureRequest_CouldNotLoadData")}</Alert> : null}
            {preview}
            <div className='mt-2'>
                <AsyncButton
                    variant='outline-primary'
                    onClick={download}
                    isExecuting={isDownloading}
                    activeText={resolveText("SignatureRequest_DownloadData")}
                    executingText={resolveText("Loading...")}
                />
            </div>
        </div>
    );

};
