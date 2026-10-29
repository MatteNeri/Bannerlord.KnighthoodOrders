<?xml version="1.0" encoding="utf-8"?>
<!-- Bannerlord applies this transform to the merged WeaponDescriptions before loading it.
     Admit only our hidden javelin heads; preserve every existing piece, flag and attribute. -->
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="xml" encoding="utf-8" />
  <xsl:template match="@*|node()">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='Javelin' or @id='OneHandedPolearm_JavelinAlternative']/AvailablePieces">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="not(AvailablePiece[@id='bko_dune_wind_javelin_blade'])">
        <AvailablePiece id="bko_dune_wind_javelin_blade" />
      </xsl:if>
      <xsl:if test="not(AvailablePiece[@id='bko_golden_guard_javelin_blade'])">
        <AvailablePiece id="bko_golden_guard_javelin_blade" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='OneHandedPolearm']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='spear_blade_6'] and not(AvailablePiece[@id='bko_squire_spear_blade_6'])">
        <AvailablePiece id="bko_squire_spear_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_knight_spear_blade_11'])">
        <AvailablePiece id="bko_knight_spear_blade_11" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_squire_spear_blade_42'])">
        <AvailablePiece id="bko_squire_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_knight_spear_blade_42'])">
        <AvailablePiece id="bko_knight_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_squire_spear_blade_41'])">
        <AvailablePiece id="bko_squire_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_knight_spear_blade_41'])">
        <AvailablePiece id="bko_knight_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_7'] and not(AvailablePiece[@id='bko_squire_spear_blade_7'])">
        <AvailablePiece id="bko_squire_spear_blade_7" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_4'] and not(AvailablePiece[@id='bko_knight_spear_blade_4'])">
        <AvailablePiece id="bko_knight_spear_blade_4" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_27'] and not(AvailablePiece[@id='bko_knight_spear_blade_27'])">
        <AvailablePiece id="bko_knight_spear_blade_27" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_squire_spear_blade_19'])">
        <AvailablePiece id="bko_squire_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_36'] and not(AvailablePiece[@id='bko_knight_spear_blade_36'])">
        <AvailablePiece id="bko_knight_spear_blade_36" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_knight_spear_blade_19'])">
        <AvailablePiece id="bko_knight_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_squire_spear_blade_11'])">
        <AvailablePiece id="bko_squire_spear_blade_11" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='TwoHandedPolearm']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='spear_blade_6'] and not(AvailablePiece[@id='bko_squire_spear_blade_6'])">
        <AvailablePiece id="bko_squire_spear_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_knight_spear_blade_11'])">
        <AvailablePiece id="bko_knight_spear_blade_11" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_squire_spear_blade_42'])">
        <AvailablePiece id="bko_squire_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_knight_spear_blade_42'])">
        <AvailablePiece id="bko_knight_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_squire_spear_blade_41'])">
        <AvailablePiece id="bko_squire_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_knight_spear_blade_41'])">
        <AvailablePiece id="bko_knight_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_7'] and not(AvailablePiece[@id='bko_squire_spear_blade_7'])">
        <AvailablePiece id="bko_squire_spear_blade_7" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_4'] and not(AvailablePiece[@id='bko_knight_spear_blade_4'])">
        <AvailablePiece id="bko_knight_spear_blade_4" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_27'] and not(AvailablePiece[@id='bko_knight_spear_blade_27'])">
        <AvailablePiece id="bko_knight_spear_blade_27" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_squire_spear_blade_19'])">
        <AvailablePiece id="bko_squire_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_36'] and not(AvailablePiece[@id='bko_knight_spear_blade_36'])">
        <AvailablePiece id="bko_knight_spear_blade_36" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_knight_spear_blade_19'])">
        <AvailablePiece id="bko_knight_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_squire_spear_blade_11'])">
        <AvailablePiece id="bko_squire_spear_blade_11" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='TwoHandedPolearm_Couchable']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='spear_blade_6'] and not(AvailablePiece[@id='bko_squire_spear_blade_6'])">
        <AvailablePiece id="bko_squire_spear_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_knight_spear_blade_11'])">
        <AvailablePiece id="bko_knight_spear_blade_11" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_squire_spear_blade_42'])">
        <AvailablePiece id="bko_squire_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_knight_spear_blade_42'])">
        <AvailablePiece id="bko_knight_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_squire_spear_blade_41'])">
        <AvailablePiece id="bko_squire_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_knight_spear_blade_41'])">
        <AvailablePiece id="bko_knight_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_7'] and not(AvailablePiece[@id='bko_squire_spear_blade_7'])">
        <AvailablePiece id="bko_squire_spear_blade_7" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_4'] and not(AvailablePiece[@id='bko_knight_spear_blade_4'])">
        <AvailablePiece id="bko_knight_spear_blade_4" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_27'] and not(AvailablePiece[@id='bko_knight_spear_blade_27'])">
        <AvailablePiece id="bko_knight_spear_blade_27" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_squire_spear_blade_19'])">
        <AvailablePiece id="bko_squire_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_36'] and not(AvailablePiece[@id='bko_knight_spear_blade_36'])">
        <AvailablePiece id="bko_knight_spear_blade_36" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_knight_spear_blade_19'])">
        <AvailablePiece id="bko_knight_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_squire_spear_blade_11'])">
        <AvailablePiece id="bko_squire_spear_blade_11" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='TwoHandedPolearm_Pike']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='spear_blade_6'] and not(AvailablePiece[@id='bko_squire_spear_blade_6'])">
        <AvailablePiece id="bko_squire_spear_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_knight_spear_blade_11'])">
        <AvailablePiece id="bko_knight_spear_blade_11" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_squire_spear_blade_42'])">
        <AvailablePiece id="bko_squire_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_knight_spear_blade_42'])">
        <AvailablePiece id="bko_knight_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_squire_spear_blade_41'])">
        <AvailablePiece id="bko_squire_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_knight_spear_blade_41'])">
        <AvailablePiece id="bko_knight_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_7'] and not(AvailablePiece[@id='bko_squire_spear_blade_7'])">
        <AvailablePiece id="bko_squire_spear_blade_7" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_4'] and not(AvailablePiece[@id='bko_knight_spear_blade_4'])">
        <AvailablePiece id="bko_knight_spear_blade_4" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_27'] and not(AvailablePiece[@id='bko_knight_spear_blade_27'])">
        <AvailablePiece id="bko_knight_spear_blade_27" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_squire_spear_blade_19'])">
        <AvailablePiece id="bko_squire_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_36'] and not(AvailablePiece[@id='bko_knight_spear_blade_36'])">
        <AvailablePiece id="bko_knight_spear_blade_36" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_knight_spear_blade_19'])">
        <AvailablePiece id="bko_knight_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_squire_spear_blade_11'])">
        <AvailablePiece id="bko_squire_spear_blade_11" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='TwoHandedPolearm_Bracing']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='spear_blade_6'] and not(AvailablePiece[@id='bko_squire_spear_blade_6'])">
        <AvailablePiece id="bko_squire_spear_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_knight_spear_blade_11'])">
        <AvailablePiece id="bko_knight_spear_blade_11" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_squire_spear_blade_42'])">
        <AvailablePiece id="bko_squire_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_knight_spear_blade_42'])">
        <AvailablePiece id="bko_knight_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_squire_spear_blade_41'])">
        <AvailablePiece id="bko_squire_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_knight_spear_blade_41'])">
        <AvailablePiece id="bko_knight_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_4'] and not(AvailablePiece[@id='bko_knight_spear_blade_4'])">
        <AvailablePiece id="bko_knight_spear_blade_4" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_27'] and not(AvailablePiece[@id='bko_knight_spear_blade_27'])">
        <AvailablePiece id="bko_knight_spear_blade_27" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_squire_spear_blade_19'])">
        <AvailablePiece id="bko_squire_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_36'] and not(AvailablePiece[@id='bko_knight_spear_blade_36'])">
        <AvailablePiece id="bko_knight_spear_blade_36" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_knight_spear_blade_19'])">
        <AvailablePiece id="bko_knight_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_squire_spear_blade_11'])">
        <AvailablePiece id="bko_squire_spear_blade_11" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='TwoHandedPolearm_Thrown']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='spear_blade_6'] and not(AvailablePiece[@id='bko_squire_spear_blade_6'])">
        <AvailablePiece id="bko_squire_spear_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_knight_spear_blade_11'])">
        <AvailablePiece id="bko_knight_spear_blade_11" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_squire_spear_blade_42'])">
        <AvailablePiece id="bko_squire_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_knight_spear_blade_42'])">
        <AvailablePiece id="bko_knight_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_squire_spear_blade_41'])">
        <AvailablePiece id="bko_squire_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_knight_spear_blade_41'])">
        <AvailablePiece id="bko_knight_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_7'] and not(AvailablePiece[@id='bko_squire_spear_blade_7'])">
        <AvailablePiece id="bko_squire_spear_blade_7" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_4'] and not(AvailablePiece[@id='bko_knight_spear_blade_4'])">
        <AvailablePiece id="bko_knight_spear_blade_4" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_27'] and not(AvailablePiece[@id='bko_knight_spear_blade_27'])">
        <AvailablePiece id="bko_knight_spear_blade_27" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_squire_spear_blade_19'])">
        <AvailablePiece id="bko_squire_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_36'] and not(AvailablePiece[@id='bko_knight_spear_blade_36'])">
        <AvailablePiece id="bko_knight_spear_blade_36" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_19'] and not(AvailablePiece[@id='bko_knight_spear_blade_19'])">
        <AvailablePiece id="bko_knight_spear_blade_19" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_11'] and not(AvailablePiece[@id='bko_squire_spear_blade_11'])">
        <AvailablePiece id="bko_squire_spear_blade_11" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='OneHandedSword']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='vlandian_blade_5'] and not(AvailablePiece[@id='bko_squire_vlandian_blade_5'])">
        <AvailablePiece id="bko_squire_vlandian_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='vlandian_blade_5'] and not(AvailablePiece[@id='bko_knight_vlandian_blade_5'])">
        <AvailablePiece id="bko_knight_vlandian_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='battania_blade_1'] and not(AvailablePiece[@id='bko_squire_battania_blade_1'])">
        <AvailablePiece id="bko_squire_battania_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_6'] and not(AvailablePiece[@id='bko_knight_empire_blade_6'])">
        <AvailablePiece id="bko_knight_empire_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='sturgian_blade_6'] and not(AvailablePiece[@id='bko_squire_sturgian_blade_6'])">
        <AvailablePiece id="bko_squire_sturgian_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='sturgian_blade_6'] and not(AvailablePiece[@id='bko_knight_sturgian_blade_6'])">
        <AvailablePiece id="bko_knight_sturgian_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_5'] and not(AvailablePiece[@id='bko_squire_empire_blade_5'])">
        <AvailablePiece id="bko_squire_empire_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_5'] and not(AvailablePiece[@id='bko_knight_empire_blade_5'])">
        <AvailablePiece id="bko_knight_empire_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='aserai_blade_8'] and not(AvailablePiece[@id='bko_squire_aserai_blade_8'])">
        <AvailablePiece id="bko_squire_aserai_blade_8" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='aserai_blade_8'] and not(AvailablePiece[@id='bko_knight_aserai_blade_8'])">
        <AvailablePiece id="bko_knight_aserai_blade_8" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='khuzait_blade_1'] and not(AvailablePiece[@id='bko_knight_khuzait_blade_1'])">
        <AvailablePiece id="bko_knight_khuzait_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='khuzait_blade_1'] and not(AvailablePiece[@id='bko_squire_khuzait_blade_1'])">
        <AvailablePiece id="bko_squire_khuzait_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='battania_blade_1'] and not(AvailablePiece[@id='bko_knight_battania_blade_1'])">
        <AvailablePiece id="bko_knight_battania_blade_1" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='OneHandedBastardSword']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='vlandian_blade_5'] and not(AvailablePiece[@id='bko_squire_vlandian_blade_5'])">
        <AvailablePiece id="bko_squire_vlandian_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='vlandian_blade_5'] and not(AvailablePiece[@id='bko_knight_vlandian_blade_5'])">
        <AvailablePiece id="bko_knight_vlandian_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='battania_blade_1'] and not(AvailablePiece[@id='bko_squire_battania_blade_1'])">
        <AvailablePiece id="bko_squire_battania_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_6'] and not(AvailablePiece[@id='bko_knight_empire_blade_6'])">
        <AvailablePiece id="bko_knight_empire_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='sturgian_blade_6'] and not(AvailablePiece[@id='bko_squire_sturgian_blade_6'])">
        <AvailablePiece id="bko_squire_sturgian_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='sturgian_blade_6'] and not(AvailablePiece[@id='bko_knight_sturgian_blade_6'])">
        <AvailablePiece id="bko_knight_sturgian_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_5'] and not(AvailablePiece[@id='bko_squire_empire_blade_5'])">
        <AvailablePiece id="bko_squire_empire_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_5'] and not(AvailablePiece[@id='bko_knight_empire_blade_5'])">
        <AvailablePiece id="bko_knight_empire_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='aserai_blade_8'] and not(AvailablePiece[@id='bko_squire_aserai_blade_8'])">
        <AvailablePiece id="bko_squire_aserai_blade_8" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='aserai_blade_8'] and not(AvailablePiece[@id='bko_knight_aserai_blade_8'])">
        <AvailablePiece id="bko_knight_aserai_blade_8" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='khuzait_blade_1'] and not(AvailablePiece[@id='bko_knight_khuzait_blade_1'])">
        <AvailablePiece id="bko_knight_khuzait_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='khuzait_blade_1'] and not(AvailablePiece[@id='bko_squire_khuzait_blade_1'])">
        <AvailablePiece id="bko_squire_khuzait_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='battania_blade_1'] and not(AvailablePiece[@id='bko_knight_battania_blade_1'])">
        <AvailablePiece id="bko_knight_battania_blade_1" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='OneHandedBastardSwordAlternative']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='vlandian_blade_5'] and not(AvailablePiece[@id='bko_squire_vlandian_blade_5'])">
        <AvailablePiece id="bko_squire_vlandian_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='vlandian_blade_5'] and not(AvailablePiece[@id='bko_knight_vlandian_blade_5'])">
        <AvailablePiece id="bko_knight_vlandian_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='battania_blade_1'] and not(AvailablePiece[@id='bko_squire_battania_blade_1'])">
        <AvailablePiece id="bko_squire_battania_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_6'] and not(AvailablePiece[@id='bko_knight_empire_blade_6'])">
        <AvailablePiece id="bko_knight_empire_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='sturgian_blade_6'] and not(AvailablePiece[@id='bko_squire_sturgian_blade_6'])">
        <AvailablePiece id="bko_squire_sturgian_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='sturgian_blade_6'] and not(AvailablePiece[@id='bko_knight_sturgian_blade_6'])">
        <AvailablePiece id="bko_knight_sturgian_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_5'] and not(AvailablePiece[@id='bko_squire_empire_blade_5'])">
        <AvailablePiece id="bko_squire_empire_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_5'] and not(AvailablePiece[@id='bko_knight_empire_blade_5'])">
        <AvailablePiece id="bko_knight_empire_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='aserai_blade_8'] and not(AvailablePiece[@id='bko_squire_aserai_blade_8'])">
        <AvailablePiece id="bko_squire_aserai_blade_8" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='aserai_blade_8'] and not(AvailablePiece[@id='bko_knight_aserai_blade_8'])">
        <AvailablePiece id="bko_knight_aserai_blade_8" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='khuzait_blade_1'] and not(AvailablePiece[@id='bko_knight_khuzait_blade_1'])">
        <AvailablePiece id="bko_knight_khuzait_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='khuzait_blade_1'] and not(AvailablePiece[@id='bko_squire_khuzait_blade_1'])">
        <AvailablePiece id="bko_squire_khuzait_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='battania_blade_1'] and not(AvailablePiece[@id='bko_knight_battania_blade_1'])">
        <AvailablePiece id="bko_knight_battania_blade_1" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='TwoHandedSword']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='vlandian_blade_5'] and not(AvailablePiece[@id='bko_squire_vlandian_blade_5'])">
        <AvailablePiece id="bko_squire_vlandian_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='vlandian_blade_5'] and not(AvailablePiece[@id='bko_knight_vlandian_blade_5'])">
        <AvailablePiece id="bko_knight_vlandian_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='battania_blade_1'] and not(AvailablePiece[@id='bko_squire_battania_blade_1'])">
        <AvailablePiece id="bko_squire_battania_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_6'] and not(AvailablePiece[@id='bko_knight_empire_blade_6'])">
        <AvailablePiece id="bko_knight_empire_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='sturgian_blade_6'] and not(AvailablePiece[@id='bko_squire_sturgian_blade_6'])">
        <AvailablePiece id="bko_squire_sturgian_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='sturgian_blade_6'] and not(AvailablePiece[@id='bko_knight_sturgian_blade_6'])">
        <AvailablePiece id="bko_knight_sturgian_blade_6" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_5'] and not(AvailablePiece[@id='bko_squire_empire_blade_5'])">
        <AvailablePiece id="bko_squire_empire_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='empire_blade_5'] and not(AvailablePiece[@id='bko_knight_empire_blade_5'])">
        <AvailablePiece id="bko_knight_empire_blade_5" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='aserai_blade_8'] and not(AvailablePiece[@id='bko_squire_aserai_blade_8'])">
        <AvailablePiece id="bko_squire_aserai_blade_8" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='aserai_blade_8'] and not(AvailablePiece[@id='bko_knight_aserai_blade_8'])">
        <AvailablePiece id="bko_knight_aserai_blade_8" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='khuzait_blade_1'] and not(AvailablePiece[@id='bko_knight_khuzait_blade_1'])">
        <AvailablePiece id="bko_knight_khuzait_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='khuzait_blade_1'] and not(AvailablePiece[@id='bko_squire_khuzait_blade_1'])">
        <AvailablePiece id="bko_squire_khuzait_blade_1" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='battania_blade_1'] and not(AvailablePiece[@id='bko_knight_battania_blade_1'])">
        <AvailablePiece id="bko_knight_battania_blade_1" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='OneHandedPolearm_JavelinAlternative']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="not(AvailablePiece[@id='bko_dune_wind_javelin_blade'])">
        <AvailablePiece id="bko_dune_wind_javelin_blade" />
      </xsl:if>
      <xsl:if test="not(AvailablePiece[@id='bko_golden_guard_javelin_blade'])">
        <AvailablePiece id="bko_golden_guard_javelin_blade" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_squire_spear_blade_42'])">
        <AvailablePiece id="bko_squire_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_knight_spear_blade_42'])">
        <AvailablePiece id="bko_knight_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_squire_spear_blade_41'])">
        <AvailablePiece id="bko_squire_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_knight_spear_blade_41'])">
        <AvailablePiece id="bko_knight_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_27'] and not(AvailablePiece[@id='bko_knight_spear_blade_27'])">
        <AvailablePiece id="bko_knight_spear_blade_27" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='Javelin']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="not(AvailablePiece[@id='bko_dune_wind_javelin_blade'])">
        <AvailablePiece id="bko_dune_wind_javelin_blade" />
      </xsl:if>
      <xsl:if test="not(AvailablePiece[@id='bko_golden_guard_javelin_blade'])">
        <AvailablePiece id="bko_golden_guard_javelin_blade" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_squire_spear_blade_42'])">
        <AvailablePiece id="bko_squire_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_42'] and not(AvailablePiece[@id='bko_knight_spear_blade_42'])">
        <AvailablePiece id="bko_knight_spear_blade_42" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_squire_spear_blade_41'])">
        <AvailablePiece id="bko_squire_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_41'] and not(AvailablePiece[@id='bko_knight_spear_blade_41'])">
        <AvailablePiece id="bko_knight_spear_blade_41" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='spear_blade_27'] and not(AvailablePiece[@id='bko_knight_spear_blade_27'])">
        <AvailablePiece id="bko_knight_spear_blade_27" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='OneHandedAxe']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='axe_craft_4_head'] and not(AvailablePiece[@id='bko_knight_axe_craft_4_head'])">
        <AvailablePiece id="bko_knight_axe_craft_4_head" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='axe_craft_8_head'] and not(AvailablePiece[@id='bko_squire_axe_craft_8_head'])">
        <AvailablePiece id="bko_squire_axe_craft_8_head" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='axe_craft_13_head'] and not(AvailablePiece[@id='bko_squire_axe_craft_13_head'])">
        <AvailablePiece id="bko_squire_axe_craft_13_head" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='axe_craft_13_head'] and not(AvailablePiece[@id='bko_knight_axe_craft_13_head'])">
        <AvailablePiece id="bko_knight_axe_craft_13_head" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='axe_craft_8_head'] and not(AvailablePiece[@id='bko_knight_axe_craft_8_head'])">
        <AvailablePiece id="bko_knight_axe_craft_8_head" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='axe_craft_13_head'] and not(AvailablePiece[@id='bko_knight_nord_throwing_blade'])">
        <AvailablePiece id="bko_knight_nord_throwing_blade" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='ThrowingAxe']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='axe_craft_4_head'] and not(AvailablePiece[@id='bko_knight_axe_craft_4_head'])">
        <AvailablePiece id="bko_knight_axe_craft_4_head" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='axe_craft_13_head'] and not(AvailablePiece[@id='bko_squire_axe_craft_13_head'])">
        <AvailablePiece id="bko_squire_axe_craft_13_head" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='axe_craft_13_head'] and not(AvailablePiece[@id='bko_knight_axe_craft_13_head'])">
        <AvailablePiece id="bko_knight_axe_craft_13_head" />
      </xsl:if>
      <xsl:if test="AvailablePiece[@id='axe_craft_13_head'] and not(AvailablePiece[@id='bko_knight_nord_throwing_blade'])">
        <AvailablePiece id="bko_knight_nord_throwing_blade" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='OneHandedBastardAxe']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='axe_craft_1_head'] and not(AvailablePiece[@id='bko_knight_axe_craft_1_head'])">
        <AvailablePiece id="bko_knight_axe_craft_1_head" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='OneHandedBastardAxeAlternative']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='axe_craft_1_head'] and not(AvailablePiece[@id='bko_knight_axe_craft_1_head'])">
        <AvailablePiece id="bko_knight_axe_craft_1_head" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
  <xsl:template match="WeaponDescriptions/WeaponDescription[@id='TwoHandedAxe']/AvailablePieces" priority="2">
    <xsl:copy>
      <xsl:apply-templates select="@*|node()" />
      <xsl:if test="AvailablePiece[@id='axe_craft_1_head'] and not(AvailablePiece[@id='bko_knight_axe_craft_1_head'])">
        <AvailablePiece id="bko_knight_axe_craft_1_head" />
      </xsl:if>
    </xsl:copy>
  </xsl:template>
</xsl:stylesheet>