import React from 'react';
import ProtocolLabel from 'Activity/Queue/ProtocolLabel';
import Icon from 'Components/Icon';
import IconButton from 'Components/Link/IconButton';
import Link from 'Components/Link/Link';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import Column from 'Components/Table/Column';
import TableRow from 'Components/Table/TableRow';
import Popover from 'Components/Tooltip/Popover';
import { icons, kinds, tooltipPositions } from 'Helpers/Props';
import Peers from 'InteractiveSearch/Peers';
import MovieLanguages from 'Movie/MovieLanguages';
import MovieQuality from 'Movie/MovieQuality';
import { useUiSettingsValues } from 'Settings/UI/useUiSettings';
import Release from 'typings/Release';
import formatDateTime from 'Utilities/Date/formatDateTime';
import formatAge from 'Utilities/Number/formatAge';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import styles from './BrowseRow.module.css';

interface BrowseRowProps extends Release {
  columns: Column[];
}

function BrowseRow(props: Readonly<BrowseRowProps>) {
  const {
    protocol,
    age,
    ageHours,
    ageMinutes,
    publishDate,
    title,
    infoUrl,
    indexer,
    size,
    seeders,
    leechers,
    quality,
    languages,
    rejections = [],
    columns,
  } = props;

  const { longDateFormat, timeFormat, timeZone } = useUiSettingsValues();

  return (
    <TableRow>
      {columns.map((column) => {
        const { name, isVisible } = column;

        if (!isVisible) {
          return null;
        }

        if (name === 'protocol') {
          return (
            <TableRowCell key={name}>
              <ProtocolLabel protocol={protocol} />
            </TableRowCell>
          );
        }

        if (name === 'title') {
          return (
            <TableRowCell key={name} className={styles.title}>
              <Link to={infoUrl} title={title}>
                {title}
              </Link>
            </TableRowCell>
          );
        }

        if (name === 'indexer') {
          return <TableRowCell key={name}>{indexer}</TableRowCell>;
        }

        if (name === 'quality') {
          return (
            <TableRowCell key={name}>
              <MovieQuality quality={quality} showRevision={true} />
            </TableRowCell>
          );
        }

        if (name === 'languages') {
          return (
            <TableRowCell key={name}>
              <MovieLanguages languages={languages} />
            </TableRowCell>
          );
        }

        if (name === 'size') {
          return <TableRowCell key={name}>{formatBytes(size)}</TableRowCell>;
        }

        if (name === 'age') {
          return (
            <TableRowCell
              key={name}
              title={formatDateTime(publishDate, longDateFormat, timeFormat, {
                includeSeconds: true,
                timeZone,
              })}
            >
              {formatAge(age, ageHours, ageMinutes)}
            </TableRowCell>
          );
        }

        if (name === 'peers') {
          return (
            <TableRowCell key={name}>
              {protocol === 'torrent' ? (
                <Peers seeders={seeders} leechers={leechers} />
              ) : null}
            </TableRowCell>
          );
        }

        if (name === 'publishDate') {
          return (
            <TableRowCell key={name}>
              {formatDateTime(publishDate, longDateFormat, timeFormat, {
                timeZone,
              })}
            </TableRowCell>
          );
        }

        if (name === 'rejections') {
          return (
            <TableRowCell key={name}>
              {rejections.length ? (
                <Popover
                  anchor={<Icon name={icons.DANGER} kind={kinds.DANGER} />}
                  title={translate('ReleaseRejected')}
                  body={
                    <ul>
                      {rejections.map((rejection, index) => {
                        return <li key={index}>{rejection}</li>;
                      })}
                    </ul>
                  }
                  position={tooltipPositions.LEFT}
                />
              ) : null}
            </TableRowCell>
          );
        }

        if (name === 'actions') {
          return (
            <TableRowCell key={name} className={styles.actions}>
              <IconButton
                name={icons.ADD}
                title={translate('SearchMetadataForTitle', { title })}
                to={`/add/new/movie?term=${encodeURIComponent(title)}`}
              />
            </TableRowCell>
          );
        }

        return null;
      })}
    </TableRow>
  );
}

export default BrowseRow;
