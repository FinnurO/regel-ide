import { Kjeden } from './pages/Kjeden';
import { Navigate, Route, Routes, useSearchParams } from 'react-router';
import { Sidebar } from './nav/Sidebar';
import RettskilderListe from './pages/RettskilderListe';
import RettskildeDetalj from './pages/RettskildeDetalj';
import Importer from './pages/Importer';
import HandbokOpprett from './pages/HandbokOpprett';
import TjenesterListe from './pages/TjenesterListe';
import TjenesteDetalj from './pages/TjenesteDetalj';
import HandlingDetalj from './pages/HandlingDetalj';
import HandlingerListe from './pages/HandlingerListe';
import BegreperListe from './pages/BegreperListe';
import BegrepDetalj from './pages/BegrepDetalj';
import KodelisterListe from './pages/KodelisterListe';
import KodelisteDetalj from './pages/KodelisteDetalj';
import VilkarstreListe from './pages/VilkarstreListe';
import VilkarstreDetalj from './pages/VilkarstreDetalj';
import DatasettDetalj from './pages/DatasettDetalj';
import DatasettListe from './pages/DatasettListe';
import TjenesteVeiledning from './pages/TjenesteVeiledning';
import TjenesteforslagKo from './pages/TjenesteforslagKo';
import TjenesteRegelverksreferanseforslagKo from './pages/TjenesteRegelverksreferanseforslagKo';
import HandlingRegelverksreferanseforslagKo from './pages/HandlingRegelverksreferanseforslagKo';
import BegrepsforslagKo from './pages/BegrepsforslagKo';
import BrukereListe from './pages/BrukereListe';
import VirksomheterListe from './pages/VirksomheterListe';
import VirksomhetDetalj from './pages/VirksomhetDetalj';
import VirksomhetKandidaterListe from './pages/VirksomhetKandidaterListe';
import NavnekandidaterListe from './pages/NavnekandidaterListe';
// [Ny, issue #440 PR 1] Aktørkøen erstatter /navnekandidater og /virksomhet-kandidater som godkjenningssted.
import AktorKo from './pages/AktorKo';
import NavnekandidatVeiviser from './pages/NavnekandidatVeiviser';
import Begrepskandidater from './pages/Begrepskandidater';
import BegrepDefinisjonRelasjonKo from './pages/BegrepDefinisjonRelasjonKo';
import KiOppdagelseKo from './pages/KiOppdagelseKo';
import ImportWizard from './pages/ImportWizard';
import Tjenestereise from './pages/Tjenestereise';
import AdministrasjonLovdataResynk from './pages/AdministrasjonLovdataResynk';
import KildefeilListe from './pages/KildefeilListe';
// [Ny, issue #429] Funn til vurdering.
import FunnListe from './pages/FunnListe';
import FunnDetalj from './pages/FunnDetalj';
import FunnNytt from './pages/FunnNytt';
// [Ny, issue #517] «Til vurdering» er startsiden.
import TilVurdering from './pages/TilVurdering';

/** [Ny, issue #440] /navnekandidater → /aktorko. ?rettskildeId følger med (køen filtrerer på den); ?oppdagelsesKilde og de andre
 * filtrene hører til den flate lista, så da går omdirigeringen dit. */
function TilAktorkoen() {
  const [parametre] = useSearchParams();
  const rettskildeId = parametre.get('rettskildeId');
  const andre = [...parametre.keys()].some((k) => k !== 'rettskildeId');
  if (andre) return <Navigate to={`/navnekandidater/historikk?${parametre.toString()}`} replace />;
  return <Navigate to={rettskildeId ? `/aktorko?rettskildeId=${encodeURIComponent(rettskildeId)}` : '/aktorko'} replace />;
}

function App() {
  return (
    <div className="layout">
      <Sidebar />
      <main className="innhold">
        <Routes>
          {/* [ENDRET, issue #517, Johanns avgjørelse 2026-11-27] Startsiden er «Til vurdering»: det som venter på en menneskelig
              avgjørelse, per kø. Før (Startside Alternativ 1c, 2026-08-20) sendte «/» til Tjenester, som var virksomhetens eget
              arbeidsprodukt; nå er det vurderingene som holder modellen igjen, som er stedet å begynne. */}
          <Route path="/" element={<TilVurdering />} />
          <Route path="/rettskilder" element={<RettskilderListe />} />
          <Route path="/rettskilder/:id" element={<RettskildeDetalj />} />
          <Route path="/importer" element={<Importer />} />
          <Route path="/importer/rettighetsmodell" element={<ImportWizard />} />
          <Route path="/tjenestereise" element={<Tjenestereise />} />
          <Route path="/handboker/ny" element={<HandbokOpprett />} />
          <Route path="/kjeden" element={<Kjeden />} />
          <Route path="/kjeden/:rettskildeId" element={<Kjeden />} />
          <Route path="/tjenester" element={<TjenesterListe />} />
          <Route path="/tjenester/forslag" element={<TjenesteforslagKo />} />
          <Route path="/tjenester/regelverksreferanse-forslag" element={<TjenesteRegelverksreferanseforslagKo />} />
          <Route path="/tjenester/handlinger/regelverksreferanse-forslag" element={<HandlingRegelverksreferanseforslagKo />} />
          <Route path="/tjenester/:id" element={<TjenesteDetalj />} />
          <Route path="/tjenester/:tjenesteId/handlinger/:handlingId" element={<HandlingDetalj />} />
          <Route path="/handlinger" element={<HandlingerListe />} />
          <Route path="/begreper" element={<BegreperListe />} />
          <Route path="/begreper/forslag" element={<BegrepsforslagKo />} />
          <Route path="/begreper/:id" element={<BegrepDetalj />} />
          <Route path="/kodelister" element={<KodelisterListe />} />
          <Route path="/kodelister/:id" element={<KodelisteDetalj />} />
          <Route path="/vilkarstre" element={<VilkarstreListe />} />
          <Route path="/vilkarstre/:rotnodeId" element={<VilkarstreDetalj />} />
          <Route path="/datasett" element={<DatasettListe />} />
          <Route path="/datasett/:id" element={<DatasettDetalj />} />
          <Route path="/tjenester/:id/veiledning" element={<TjenesteVeiledning />} />
          <Route path="/brukere" element={<BrukereListe />} />
          <Route path="/administrasjon/lovdata-resynk" element={<AdministrasjonLovdataResynk />} />
          <Route path="/kildefeil" element={<KildefeilListe />} />
          <Route path="/funn" element={<FunnListe />} />
          <Route path="/funn/ny" element={<FunnNytt />} />
          <Route path="/funn/:id" element={<FunnDetalj />} />
          <Route path="/virksomheter" element={<VirksomheterListe />} />
          <Route path="/virksomheter/:id" element={<VirksomhetDetalj />} />
          <Route path="/virksomhet-kandidater" element={<VirksomhetKandidaterListe />} />
          {/* [ENDRET, issue #440] /navnekandidater omdirigeres til aktørkøen (rettskildefilteret følger med). Den flate lista står som
              historikk. /virksomhet-kandidater er tatt ut av menyen, men ruten står. */}
          <Route path="/aktorko" element={<AktorKo />} />
          <Route path="/navnekandidater" element={<TilAktorkoen />} />
          <Route path="/navnekandidater/historikk" element={<NavnekandidaterListe />} />
          <Route path="/ki-oppdagelse" element={<KiOppdagelseKo />} />
          {/* [Ny, navnekandidat-wizard-runden, 2026-09-07] Behandling av ÉN kandidat, ende til ende. */}
          <Route path="/navnekandidater/:id/behandle" element={<NavnekandidatVeiviser />} />
          <Route path="/begrepskandidater" element={<Begrepskandidater />} />
          <Route path="/begrep-definisjon-relasjoner" element={<BegrepDefinisjonRelasjonKo />} />
        </Routes>
      </main>
    </div>
  );
}

export default App;
